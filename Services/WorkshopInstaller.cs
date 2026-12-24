using System.IO.Compression;
using System.Net.Http;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

public record InstallResult(bool Success, string Message, List<string> InstalledMaps);

/// <summary>
/// Eski CS:GO atölye öğesini (file_url → zip) indirir, içindeki .bsp dosyalarını doğrular (VBSP imzası)
/// ve CS:GO Legacy'nin csgo\maps klasörüne kopyalar. .nav/.txt gibi yardımcı dosyalar da taşınır.
/// </summary>
public sealed class WorkshopInstaller
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    private static readonly string[] SiblingExtensions = { ".nav", ".txt", ".kv", ".json" };

    public async Task<InstallResult> InstallAsync(
        WorkshopItem item, string mapsFolder, IProgress<string>? progress = null,
        IProgress<double>? percent = null, CancellationToken ct = default)
    {
        if (!item.IsLegacy)
            return new InstallResult(false,
                "Bu öğe CS2 atölyesine ait (Source 2 VPK). CS:GO Legacy (Source 1) bu haritayı açamaz.", new List<string>());

        if (string.IsNullOrEmpty(mapsFolder) || !Directory.Exists(mapsFolder))
            return new InstallResult(false, "CS:GO Legacy maps klasörü bulunamadı.", new List<string>());

        // Bellek koruması: indirme + geçici zip + çıkarma için boş RAM yeterli değilse işlemi hiç başlatma.
        var neededBytes = Math.Max(item.SizeBytes, 50L * 1024 * 1024) + 128L * 1024 * 1024;
        if (!MemoryGuard.CanStartHeavyOperation(neededBytes, out var memoryMessage))
        {
            MemoryGuard.Log("MEMORY_BLOCK", null, $"{item.Title}: {memoryMessage}");
            return new InstallResult(false, memoryMessage, new List<string>());
        }

        var tempZip = Path.Combine(Path.GetTempPath(), "csws_ws_" + item.Id + ".zip");

        try
        {
            progress?.Report($"İndiriliyor: {item.Title} ({item.SizeText})...");
            await DownloadAsync(item.FileUrl, tempZip, item.SizeBytes, progress, percent, ct);

            progress?.Report("Zip açılıyor, .bsp aranıyor...");
            var installed = new List<string>();

            // Tek bir açık arşiv içinde hem incele hem çıkar (entry'ler kapatılmış arşive bağlıdır).
            using var zip = ZipFile.OpenRead(tempZip);

            var bspEntries = zip.Entries
                .Where(e => e.Name.EndsWith(".bsp", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (bspEntries.Count == 0)
                return new InstallResult(false,
                    "Zip içinde .bsp bulunamadı (bu öğe harita değil ya da paketlenmiş olabilir).", new List<string>());

            foreach (var entry in bspEntries)
            {
                var fileName = Path.GetFileName(entry.FullName);
                if (!fileName.EndsWith(".bsp", StringComparison.OrdinalIgnoreCase)) continue;

                // VBSP imzası: Source 1 haritası olmalı
                if (!HasVbspSignature(entry))
                {
                    progress?.Report($"Atlandı (Source 1 haritası değil): {fileName}");
                    continue;
                }

                var target = Path.Combine(mapsFolder, fileName);
                progress?.Report($"Kopyalanıyor: {fileName} ({entry.Length / 1048576.0:0.0} MB)");
                entry.ExtractToFile(target, overwrite: true);
                installed.Add(Path.GetFileNameWithoutExtension(fileName));
                percent?.Report(100);

                // Aynı klasördeki yardımcı dosyalar (.nav vb.)
                var entryDir = (Path.GetDirectoryName(entry.FullName) ?? "").Replace('\\', '/');
                var baseName = Path.GetFileNameWithoutExtension(fileName);
                foreach (var sibling in zip.Entries)
                {
                    var ext = Path.GetExtension(sibling.Name).ToLowerInvariant();
                    if (!SiblingExtensions.Contains(ext)) continue;

                    var siblingDir = (Path.GetDirectoryName(sibling.FullName) ?? "").Replace('\\', '/');
                    if (!string.Equals(siblingDir, entryDir, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(Path.GetFileNameWithoutExtension(sibling.Name), baseName, StringComparison.OrdinalIgnoreCase)) continue;

                    sibling.ExtractToFile(Path.Combine(mapsFolder, sibling.Name), overwrite: true);
                }
            }

            return installed.Count == 0
                ? new InstallResult(false, "Zip içindeki .bsp Source 1 haritası değildi; hiçbir şey kurulmadı.", installed)
                : new InstallResult(true, $"Kuruldu: {string.Join(", ", installed)} → csgo\\maps", installed);
        }
        catch (OperationCanceledException)
        {
            return new InstallResult(false, "İndirme iptal edildi.", new List<string>());
        }
        catch (OutOfMemoryException)
        {
            MemoryGuard.Log("OUT_OF_MEMORY_INSTALL", null, item.Title);
            ImageCache.ClearMemory();
            return new InstallResult(false, "Bellek dolduğu için kurulum durduruldu; görsel önbelleği boşaltıldı. Tekrar deneyin.", new List<string>());
        }
        catch (Exception ex)
        {
            return new InstallResult(false, "Kurulum hatası: " + ex.Message, new List<string>());
        }
        finally
        {
            try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { /* yoksay */ }
        }
    }

    private static bool HasVbspSignature(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        var header = new byte[4];
        var read = stream.Read(header, 0, 4);
        return read == 4 && header[0] == 'V' && header[1] == 'B' && header[2] == 'S' && header[3] == 'P';
    }

    private static async Task DownloadAsync(
        string url, string target, long expectedSize,
        IProgress<string>? progress, IProgress<double>? percent, CancellationToken ct)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? expectedSize;
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        await using var output = File.Create(target);

        var buffer = new byte[81920];
        long readTotal = 0;
        var lastReport = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            readTotal += read;

            if (total > 0 && readTotal - lastReport > 512 * 1024)
            {
                lastReport = (int)readTotal;
                var percentage = readTotal * 100.0 / total;
                percent?.Report(percentage);
                progress?.Report($"İndiriliyor: %{percentage:0} ({readTotal / 1048576.0:0.0} / {total / 1048576.0:0.0} MB)");
            }
        }

        if (total > 0) percent?.Report(100);
    }
}

using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace CsgoLegacyWorkshop.Services;

public sealed record UpdateInfo(string Version, string Tag, string Notes, string AssetName, string DownloadUrl, long Size);

public enum UpdateOutcome
{
    UpToDate,
    Restarting,
    Error
}

public sealed record UpdateResult(UpdateOutcome Outcome, string Version, string? Error);

/// <summary>
/// GitHub Releases üzerinden güncelleme denetimi ve otomatik güncelleme.
/// Yeni sürüm varsa çalışan mimariye (x64/x86) uygun zip indirilir, geçici klasöre açılır ve
/// uygulama kapandıktan sonra exe'yi değiştirip uygulamayı yeniden başlatan bir cmd betiği çalıştırılır.
/// </summary>
public sealed class UpdateService
{
    private static readonly HttpClient Http = CreateHttp();
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static HttpClient CreateHttp()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        // GitHub API User-Agent ister
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "CsgoLegacyWorkshop/" + AppInfo.Version);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/vnd.github+json");
        return client;
    }

    /// <summary>En son sürümü sorgular. Güncelsе (null, null) döndürür.</summary>
    public async Task<(UpdateInfo? Info, string? Error)> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            var url = $"https://api.github.com/repos/{AppInfo.GitHubOwner}/{AppInfo.GitHubRepo}/releases/latest";
            using var response = await Http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return (null, $"HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;

            var tag = GetString(root, "tag_name");
            var notes = GetString(root, "body");
            var versionText = tag.TrimStart('v', 'V');
            if (!Version.TryParse(versionText, out var latest)) return (null, "invalid version");

            if (latest <= AppInfo.CurrentVersion) return (null, null);

            // Çalışan mimariye uygun paket: ...-win-x64.zip / ...-win-x86.zip
            var arch = RuntimeInformation.ProcessArchitecture == Architecture.X86 ? "x86" : "x64";
            string? assetName = null, downloadUrl = null;
            long size = 0;

            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                // Önce mimariye uyanı ara; yoksa ilk zip'e düş.
                foreach (var pass in new[] { 0, 1 })
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = GetString(asset, "name");
                        if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                        if (pass == 0 && !name.Contains("win-" + arch, StringComparison.OrdinalIgnoreCase)) continue;

                        assetName = name;
                        downloadUrl = GetString(asset, "browser_download_url");
                        size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var sv) ? sv : 0;
                        break;
                    }

                    if (downloadUrl is not null) break;
                }
            }

            if (string.IsNullOrEmpty(downloadUrl)) return (null, "no release asset");
            return (new UpdateInfo(versionText, tag, notes, assetName ?? "", downloadUrl, size), null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    /// <summary>
    /// Denetler; yeni sürüm varsa indirir, hazırlar ve uygulamayı yeniden başlatır (bu çağrı geri dönmez).
    /// Aynı anda yalnızca bir güncelleme işlemi çalışır.
    /// </summary>
    public async Task<UpdateResult> CheckAndInstallAsync(Action<string>? onStatus = null, CancellationToken ct = default)
    {
        if (!await Gate.WaitAsync(0, ct))
            return new UpdateResult(UpdateOutcome.Error, "", Loc.T("updateBusy"));

        try
        {
            onStatus?.Invoke(Loc.T("updateChecking"));
            var (info, error) = await CheckAsync(ct);
            if (error is not null) return new UpdateResult(UpdateOutcome.Error, "", error);
            if (info is null) return new UpdateResult(UpdateOutcome.UpToDate, AppInfo.Version, null);

            onStatus?.Invoke(Loc.F("updateAvailable", info.Version));
            var newDir = await DownloadAndPrepareAsync(info, (percent, read, total) =>
                onStatus?.Invoke(Loc.F("updateDownloading", percent, read / 1048576.0, total / 1048576.0)), ct);

            onStatus?.Invoke(Loc.F("updateRestarting", info.Version));
            await Task.Delay(1200, ct);

            StartUpdaterAndExit(newDir);
            return new UpdateResult(UpdateOutcome.Restarting, info.Version, null);
        }
        catch (OperationCanceledException)
        {
            return new UpdateResult(UpdateOutcome.Error, "", "cancelled");
        }
        catch (Exception ex)
        {
            return new UpdateResult(UpdateOutcome.Error, "", ex.Message);
        }
        finally
        {
            Gate.Release();
        }
    }

    private static string GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";

    /// <summary>Zip'i indirir, geçici klasöre açar ve yeni exe'nin bulunduğu klasörü döndürür.</summary>
    private static async Task<string> DownloadAndPrepareAsync(
        UpdateInfo info, Action<int, long, long>? progress, CancellationToken ct)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "CsgoLegacyWorkshop_update");
        if (Directory.Exists(workDir)) Directory.Delete(workDir, true);
        Directory.CreateDirectory(workDir);

        var zipPath = Path.Combine(workDir, "update.zip");
        using (var response = await Http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? info.Size;

            await using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = File.Create(zipPath);

            var buffer = new byte[81920];
            long read = 0;
            var lastPercent = -1;
            int n;
            while ((n = await input.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, n), ct);
                read += n;
                var percent = total > 0 ? (int)(read * 100 / total) : 0;
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    progress?.Invoke(percent, read, total);
                }
            }
        }

        var newDir = Path.Combine(workDir, "new");
        ZipFile.ExtractToDirectory(zipPath, newDir);

        if (!File.Exists(Path.Combine(newDir, "CsgoLegacyWorkshop.exe")))
            throw new InvalidOperationException("update package has no CsgoLegacyWorkshop.exe");

        return newDir;
    }

    /// <summary>
    /// Uygulama kapanana kadar bekleyip yeni exe'yi (ve varsa Assets klasörünü) yerine kopyalayan,
    /// sonra uygulamayı yeniden başlatan PowerShell betiğini çalıştırır ve mevcut süreci kapatır.
    /// Data klasörü (ayarlar, arşiv, favoriler, kurulu harita kaydı) korunur.
    ///
    /// Betik cmd yerine PowerShell -EncodedCommand (UTF-16LE base64) ile çalışır:
    /// cmd.exe .cmd dosyalarını OEM kod sayfasıyla okur ve Türkçe karakterli yolları bozar
    /// (ör. "Yeni klasör" → "Yeni klas├╢r"). EncodedCommand Unicode güvenlidir.
    /// </summary>
    public static void StartUpdaterAndExit(string newDir)
    {
        var appDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
        var exeName = Path.GetFileName(Environment.ProcessPath ?? "CsgoLegacyWorkshop.exe");
        var pid = Environment.ProcessId;

        static string Q(string value) => "'" + value.Replace("'", "''") + "'";

        // PowerShell betiği: eski sürecin kapanmasını bekle, exe'yi ve Assets'i değiştir, yeniden başlat.
        var script = string.Join("\n", new[]
        {
            "$ErrorActionPreference = 'SilentlyContinue'",
            $"$appPid = {pid}",
            $"$src = {Q(newDir)}",
            $"$dst = {Q(appDir)}",
            $"$exe = {Q(exeName)}",
            "try { Wait-Process -Id $appPid -Timeout 30 -ErrorAction SilentlyContinue } catch { }",
            "Start-Sleep -Milliseconds 600",
            "$srcExe = Join-Path $src $exe",
            "$dstExe = Join-Path $dst $exe",
            "for ($i = 0; $i -lt 20; $i++) {",
            "  Copy-Item -LiteralPath $srcExe -Destination $dstExe -Force -ErrorAction SilentlyContinue",
            "  if ($?) { break }",
            "  Start-Sleep -Milliseconds 500",
            "}",
            "$srcAssets = Join-Path $src 'Assets'",
            "if (Test-Path -LiteralPath $srcAssets) {",
            "  Copy-Item -LiteralPath $srcAssets -Destination $dst -Recurse -Force -ErrorAction SilentlyContinue",
            "}",
            "Start-Process -FilePath $dstExe -WorkingDirectory $dst",
            "$work = Split-Path -Parent $src",
            "Start-Sleep -Seconds 2",
            "Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue"
        });

        var encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));

        Process.Start(new ProcessStartInfo("powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand {encoded}")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        });

        Environment.Exit(0);
    }
}

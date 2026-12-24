using System.Security.Cryptography;
using System.Text;
using Avalonia.Media.Imaging;

namespace CsgoLegacyWorkshop.Services;

/// <summary>Atölye önizleme görsellerini indirir, bellekte ve diskte önbelleğe alır.</summary>
public static class ImageCache
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly SemaphoreSlim Gate = new(4);

    private static readonly string CacheDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CsgoLegacyWorkshop", "images");

    private static readonly Dictionary<string, Bitmap?> Memory = new();
    private const int MaxMemoryEntries = 120;

    /// <summary>Kart görselleri 200 px civarında gösterilir; daha büyük çözünürlükte tutmak belleği boşa harcar.</summary>
    private const int DecodeWidth = 420;

    public static async Task<Bitmap?> GetAsync(string? url, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        lock (Memory)
        {
            if (Memory.TryGetValue(url, out var cached)) return cached;
        }

        var bytes = await LoadBytesAsync(url, ct);

        Bitmap? bitmap = null;
        if (bytes is not null && bytes.Length > 0)
        {
            try
            {
                using var ms = new MemoryStream(bytes);
                try
                {
                    bitmap = Bitmap.DecodeToWidth(ms, DecodeWidth);
                }
                catch (Exception)
                {
                    ms.Position = 0;
                    bitmap = new Bitmap(ms);
                }
            }
            catch (Exception)
            {
                bitmap = null;
            }
        }

        lock (Memory)
        {
            if (Memory.Count >= MaxMemoryEntries) Memory.Clear();
            Memory[url] = bitmap;
        }

        return bitmap;
    }

    private static async Task<byte[]?> LoadBytesAsync(string url, CancellationToken ct)
    {
        var file = Path.Combine(CacheDirectory, Hash(url) + ".img");

        try
        {
            if (File.Exists(file))
            {
                var cachedBytes = await File.ReadAllBytesAsync(file, ct);
                if (cachedBytes.Length > 0) return cachedBytes;
            }
        }
        catch (Exception)
        {
            // önbellek okunamadı, ağdan tekrar dene
        }

        await Gate.WaitAsync(ct);
        try
        {
            if (File.Exists(file))
            {
                var cachedBytes = await File.ReadAllBytesAsync(file, ct);
                if (cachedBytes.Length > 0) return cachedBytes;
            }

            var bytes = await Http.GetByteArrayAsync(url, ct);
            Directory.CreateDirectory(CacheDirectory);
            await File.WriteAllBytesAsync(file, bytes, ct);
            return bytes;
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(value)));

    /// <summary>Bellekteki çözülmüş görselleri bırakır (ör. sayfa değişiminde belleği boşaltmak için).</summary>
    public static void ClearMemory()
    {
        lock (Memory) Memory.Clear();
    }
}

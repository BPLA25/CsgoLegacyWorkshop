using System.Net.Http;
using System.Text.Json;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Steam atölye tarayıcı sayfasını (appid 730) okur; gömülü JSON'daki "results" dizisini çıkarır.
/// Eski CS:GO öğelerinde "file_url" dolu gelir (zip indirme adresi); CS2 öğelerinde boştur.
/// </summary>
public sealed class WorkshopClient
{
    private readonly HttpClient _http;

    public WorkshopClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0 Safari/537.36");
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
    }

    /// <summary>Son aramada HTML'den okunan toplam sayfa sayısı (bulunamazsa 0).</summary>
    public int LastTotalPages { get; private set; }

    public static IReadOnlyList<string> SortChoices { get; } = new[] { "Popüler", "Trend", "Yeni" };

    public static string SortKey(string choice) => choice switch
    {
        "Trend" => "trend",
        "Yeni" => "recent",
        _ => "toprated"
    };

    public async Task<List<WorkshopItem>> SearchAsync(string query, string sortKey, int page, CancellationToken ct = default)
    {
        Exception? lastError = null;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                return await SearchOnceAsync(query, sortKey, page, ct);
            }
            catch (Exception ex) when (attempt < 2 && ex is HttpRequestException or TaskCanceledException)
            {
                lastError = ex;
                await Task.Delay(1200, ct);
            }
        }

        throw lastError!;
    }

    private async Task<List<WorkshopItem>> SearchOnceAsync(string query, string sortKey, int page, CancellationToken ct)
    {
        var url = "https://steamcommunity.com/workshop/browse/?appid=730" +
                  "&searchtext=" + Uri.EscapeDataString(query ?? "") +
                  "&browsesort=" + Uri.EscapeDataString(sortKey) +
                  "&section=readonly&p=" + Math.Max(1, page);

        var html = await _http.GetStringAsync(url, ct);

        var totalMatch = System.Text.RegularExpressions.Regex.Match(html, @"total_pages\\"":\s*(\d+)");
        LastTotalPages = totalMatch.Success && int.TryParse(totalMatch.Groups[1].Value, out var tp) ? tp : 0;

        var arrayText = ExtractResultsArray(html);
        if (arrayText is null) return new List<WorkshopItem>();

        var unescaped = JsonSerializer.Deserialize<string>("\"" + arrayText + "\"") ?? arrayText;
        using var doc = JsonDocument.Parse(unescaped);

        var items = new List<WorkshopItem>();
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("publishedfileid", out var idProp)) continue;

            var item = new WorkshopItem
            {
                Id = idProp.GetString() ?? "",
                Title = GetString(element, "title"),
                Description = GetString(element, "short_description"),
                PreviewUrl = GetString(element, "preview_url"),
                FileUrl = GetString(element, "file_url"),
                SizeBytes = GetLong(element, "file_size"),
                Subscriptions = (int)GetLong(element, "subscriptions"),
                TimeUpdated = GetLong(element, "time_updated")
            };

            if (item.Id.Length > 0 && item.Title.Length > 0) items.Add(item);
        }

        return items;
    }

    /// <summary>
    /// Girdinin içinden atölye kimliğini çıkarır: tam URL'ler (sharedfiles/filedetails/?id=...,
    /// workshop/filedetails/?id=..., steam://url/CommunityFilePage/...), ?id= parametresi ya da salt sayı.
    /// Bulamazsa null.
    /// </summary>
    public static string? ExtractWorkshopId(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var text = input.Trim();

        // Salt sayı (10+ hane genelde atölye id'si)
        if (text.Length >= 6 && text.All(char.IsDigit)) return text;

        var m = System.Text.RegularExpressions.Regex.Match(text, @"[?&]id=(\d+)");
        if (m.Success) return m.Groups[1].Value;

        m = System.Text.RegularExpressions.Regex.Match(text, @"CommunityFilePage/(\d+)");
        if (m.Success) return m.Groups[1].Value;

        return null;
    }

    /// <summary>
    /// Tek bir atölye öğesini Steam API'sinden (GetPublishedFileDetails) çeker.
    /// Eski CS:GO öğelerinde file_url dolu gelir (CS:GO Legacy uyumlu), CS2 öğelerinde boştur.
    /// </summary>
    public async Task<WorkshopItem?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        try
        {
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["itemcount"] = "1",
                ["publishedfileids[0]"] = id
            });

            using var response = await _http.PostAsync(
                "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/", form, ct);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("response", out var resp) ||
                !resp.TryGetProperty("publishedfiledetails", out var details) ||
                details.ValueKind != JsonValueKind.Array || details.GetArrayLength() == 0)
                return null;

            var element = details[0];
            if (GetLong(element, "result") != 1) return null;

            var title = GetString(element, "title");
            if (string.IsNullOrWhiteSpace(title)) return null;

            return new WorkshopItem
            {
                Id = id,
                Title = title,
                Description = CleanBbCode(GetString(element, "description")),
                PreviewUrl = GetString(element, "preview_url"),
                FileUrl = GetString(element, "file_url"),
                SizeBytes = GetLong(element, "file_size"),
                Subscriptions = (int)GetLong(element, "subscriptions"),
                TimeUpdated = GetLong(element, "time_updated")
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string CleanBbCode(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var cleaned = System.Text.RegularExpressions.Regex.Replace(text, @"\[(?:/?[a-zA-Z0-9*=#;/., -]+)\]", " ");
        cleaned = cleaned.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        while (cleaned.Contains("  ")) cleaned = cleaned.Replace("  ", " ");
        return cleaned.Trim();
    }

    private static string GetString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return "";
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.ToString(),
            _ => ""
        };
    }

    private static long GetLong(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)) return number;
        if (value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), out var parsed)) return parsed;
        return 0;
    }

    /// <summary>
    /// Sayfadaki gömülü JSON içinden "results":[ ... ] dizisini çıkarır.
    /// HTML içinde JSON bir string olarak kaçışlı durur (\"results\":[); bu yüzden ayraç tespiti
    /// kaçış kurallarına (önceki ters bölü sayısı: 1 mod 4 ise ayraç, 3 mod 4 ise kaçışlı tırnak) göre yapılır.
    /// </summary>
    internal static string? ExtractResultsArray(string html)
    {
        const string marker = "results\\\":[";
        var index = html.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0) return null;

        var start = index + marker.Length - 1;
        var depth = 0;
        var inString = false;

        for (var i = start; i < html.Length; i++)
        {
            var c = html[i];
            if (c == '"')
            {
                var backslashes = 0;
                for (var p = i - 1; p >= 0 && html[p] == '\\'; p--) backslashes++;
                if (backslashes % 4 == 1) inString = !inString;
                continue;
            }

            if (inString) continue;

            if (c == '[') depth++;
            else if (c == ']')
            {
                depth--;
                if (depth == 0) return html.Substring(start, i - start + 1);
            }
        }

        return null;
    }
}

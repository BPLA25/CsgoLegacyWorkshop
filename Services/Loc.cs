using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Platform;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Çok dilli arayüz desteği. Diller `Assets/Lang/{kod}.json` dosyalarından okunur ve
/// `Application.Resources` içine `L_{anahtar}` adıyla yazılır; böylece XAML tarafındaki
/// `{DynamicResource L_...}` bağlantıları dil değişince anında güncellenir.
/// Dil "system" ise Windows'un arayüz diline göre otomatik seçilir; desteklenmeyen dilde İngilizce kullanılır.
/// </summary>
public static class Loc
{
    public sealed record LanguageOption(string Code, string NativeName);

    /// <summary>Desteklenen diller ("system" = Windows dili).</summary>
    public static IReadOnlyList<LanguageOption> Languages { get; } = new[]
    {
        new LanguageOption("system", "System"),
        new LanguageOption("tr", "Türkçe"),
        new LanguageOption("en", "English"),
        new LanguageOption("de", "Deutsch"),
        new LanguageOption("fr", "Français"),
        new LanguageOption("es", "Español"),
        new LanguageOption("it", "Italiano"),
        new LanguageOption("pt", "Português"),
        new LanguageOption("ru", "Русский"),
        new LanguageOption("pl", "Polski"),
        new LanguageOption("ja", "日本語"),
        new LanguageOption("zh", "中文"),
        new LanguageOption("ko", "한국어")
    };

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase)
    {
        "tr", "en", "de", "fr", "es", "it", "pt", "ru", "pl", "ja", "zh", "ko"
    };

    /// <summary>Kullanıcının seçtiği değer: "system" veya dil kodu.</summary>
    public static string SelectedSetting { get; private set; } = "system";

    /// <summary>Gerçekten kullanılan dil kodu (ör. "tr", "en").</summary>
    public static string ResolvedCode { get; private set; } = "en";

    /// <summary>Dil değiştiğinde tetiklenir; ViewModel'ler türetilmiş metinleri yeniler.</summary>
    public static event Action? LanguageChanged;

    private static Dictionary<string, string> _strings = new();
    private static Dictionary<string, string> _fallback = new();

    /// <summary>Anahtarı etkin dile göre çevirir; bulunamazsa İngilizceye, o da yoksa anahtara düşer.</summary>
    public static string T(string key)
    {
        if (_strings.TryGetValue(key, out var value)) return value;
        if (_fallback.TryGetValue(key, out var en)) return en;
        return key;
    }

    /// <summary>Biçimli çeviri: Loc.F("crawlDone", 1395, 1000, 1000).</summary>
    public static string F(string key, params object[] args)
    {
        try { return string.Format(CultureInfo.InvariantCulture, T(key), args); }
        catch (Exception) { return T(key); }
    }

    /// <summary>Dili uygular. setting: "system" veya desteklenen bir kod.</summary>
    public static void Apply(string? setting)
    {
        SelectedSetting = string.IsNullOrWhiteSpace(setting) ? "system" : setting.Trim();
        ResolvedCode = ResolveCode(SelectedSetting);

        var strings = LoadLanguage(ResolvedCode);
        var english = ResolvedCode == "en" ? strings : LoadLanguage("en");
        _strings = strings;
        _fallback = english;

        ApplyToResources();
        LanguageChanged?.Invoke();
    }

    /// <summary>"system" → Windows arayüz dili; desteklenmiyorsa İngilizce.</summary>
    public static string ResolveCode(string? setting)
    {
        if (!string.IsNullOrWhiteSpace(setting) &&
            !setting.Equals("system", StringComparison.OrdinalIgnoreCase) &&
            Supported.Contains(setting))
        {
            return setting.ToLowerInvariant();
        }

        try
        {
            var two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            if (Supported.Contains(two)) return two;

            // Çince bölgeleri (zh-CN, zh-TW, zh-Hans...) → zh
            var name = CultureInfo.CurrentUICulture.Name.ToLowerInvariant();
            if (name.StartsWith("zh")) return "zh";
        }
        catch (Exception)
        {
            // kültür okunamazsa İngilizceye düş
        }

        return "en";
    }

    private static Dictionary<string, string> LoadLanguage(string code)
    {
        try
        {
            var uri = new Uri($"avares://CsgoLegacyWorkshop/Assets/Lang/{code}.json");
            if (!AssetLoader.Exists(uri)) return new Dictionary<string, string>();

            using var stream = AssetLoader.Open(uri);
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            return dict ?? new Dictionary<string, string>();
        }
        catch (Exception)
        {
            return new Dictionary<string, string>();
        }
    }

    private static void ApplyToResources()
    {
        if (Application.Current is not { } app) return;

        foreach (var pair in _strings)
            app.Resources["L_" + pair.Key] = pair.Value;

        foreach (var pair in _fallback)
        {
            if (_strings.ContainsKey(pair.Key)) continue;
            app.Resources["L_" + pair.Key] = pair.Value;
        }
    }
}

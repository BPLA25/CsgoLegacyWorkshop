namespace CsgoLegacyWorkshop.Models;

/// <summary>Kullanıcının arayüz tercihleri (Data/settings.json).</summary>
public class AppSettings
{
    public string Design { get; set; } = "Klasik";     // Klasik / Neon Gece / Okyanus / Orman / Gün Batımı / Kum / Buz
    public string Theme { get; set; } = "Koyu";          // Koyu / Açık
    public string Accent { get; set; } = "Tasarım";     // Tasarım (tasarımın kendi vurgusu) / Turuncu / Mor / Turkuaz / Mavi / Pembe
    public string ViewMode { get; set; } = "Liste";      // Liste / Izgara
    public int PageSize { get; set; } = 48;              // 24 / 48 / 96
    public bool ShowListPreview { get; set; } = true;    // liste satırlarında küçük önizleme

    /// <summary>Arayüz dili: "system" (Windows dili) veya tr/en/de/fr/es/it/pt/ru/pl/ja/zh/ko.</summary>
    public string Language { get; set; } = "system";

    /// <summary>Yeni sürüm çıktığında internet varsa otomatik indirip yeniden başlat.</summary>
    public bool AutoUpdate { get; set; } = true;

    /// <summary>Son açık sayfa ("workshop" / "installed" / "settings").</summary>
    public string LastPage { get; set; } = "workshop";
}

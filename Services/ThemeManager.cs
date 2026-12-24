using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Tema (koyu/açık), hazır tasarım paletleri ve vurgu rengini uygular.
/// Tüm değerler Application.Resources üzerinde geçersiz kılınır; DynamicResource kullanan
/// kontroller anında etkilenir.
/// </summary>
public static class ThemeManager
{
    public sealed record AccentOption(string Name, string Color, string Color2)
    {
        public IBrush PreviewBrush { get; } = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Avalonia.Media.Color.Parse(Color), 0),
                new GradientStop(Avalonia.Media.Color.Parse(Color2), 1)
            }
        };
    }

    /// <summary>Tam palet tanımlayan hazır tasarım (koyu ve açık mod renkleriyle).</summary>
    public sealed record DesignPalette(
        string Name,
        string Description,
        string Accent,
        string Accent2,
        string DarkBg, string DarkSide, string DarkPanel, string DarkPanel2,
        string DarkCard, string DarkHover, string DarkSel, string DarkInset,
        string DarkLine, string DarkCardLine,
        string LightBg, string LightSide, string LightPanel, string LightPanel2,
        string LightCard, string LightHover, string LightSel, string LightInset,
        string LightLine, string LightCardLine)
    {
        // Ayarlar sayfasındaki küçük önizleme için (koyu mod renkleriyle)
        public IBrush PreviewBackground => new SolidColorBrush(Color.Parse(DarkBg));
        public IBrush PreviewPanel => new SolidColorBrush(Color.Parse(DarkPanel));
        public IBrush PreviewCard => new SolidColorBrush(Color.Parse(DarkCard));
        public IBrush PreviewAccent => new SolidColorBrush(Color.Parse(Accent));
    }

    public static IReadOnlyList<AccentOption> Accents { get; } = new[]
    {
        new AccentOption("Turuncu", "#FF8A3D", "#FFB84D"),
        new AccentOption("Mor", "#9B7BFF", "#C4A8FF"),
        new AccentOption("Turkuaz", "#2DD4BF", "#6EE7D8"),
        new AccentOption("Mavi", "#4F8DFF", "#7FB0FF"),
        new AccentOption("Pembe", "#F472B6", "#F9A8D4")
    };

    public static IReadOnlyList<DesignPalette> Designs { get; } = new[]
    {
        new DesignPalette(
            "Klasik", "Koyu antrasit zemin, turuncu vurgu — varsayılan görünüm.",
            "#FF8A3D", "#4FD1C5",
            "#0E1013", "#12151A", "#161A21", "#14181E", "#1B2029", "#232A36", "#2B3547", "#0F1217", "#222833", "#2B3341",
            "#F2F4F8", "#E8ECF3", "#FFFFFF", "#FAFBFD", "#FFFFFF", "#EEF3FB", "#DCE8FB", "#EEF1F7", "#D7DDE8", "#D7DDE8"),

        new DesignPalette(
            "Neon Gece", "Siyaha yakın mor zemin, neon menekşe ve pembe vurgular.",
            "#C86BFF", "#FF5FA2",
            "#0A0713", "#0E0A1B", "#130E25", "#100C1F", "#191231", "#241A47", "#2E2260", "#080612", "#241B42", "#2E2356",
            "#F6F0FF", "#ECE2FF", "#FFFFFF", "#FAF7FF", "#FFFFFF", "#F0E6FF", "#E2D3FF", "#F1EAFB", "#DCCDF5", "#DCCDF5"),

        new DesignPalette(
            "Okyanus", "Derin lacivert zemin, gök mavisi ve turkuaz vurgular.",
            "#38BDF8", "#2DD4BF",
            "#06121C", "#081926", "#0B2132", "#0A1B2A", "#0F2A3F", "#143A56", "#1A4869", "#051019", "#12334A", "#1A4463",
            "#ECF6FC", "#DDEFF9", "#FFFFFF", "#F5FBFF", "#FFFFFF", "#E4F3FC", "#D0EAFA", "#E9F4FB", "#C6E0EF", "#C6E0EF"),

        new DesignPalette(
            "Orman", "Koyu yeşil zemin, zümrüt ve lime vurgular.",
            "#34D399", "#A3E635",
            "#0A110C", "#0D1610", "#101C14", "#0E1811", "#16261B", "#1E3325", "#274430", "#070D09", "#1B2E20", "#243C2B",
            "#F0F7F1", "#E2EFE4", "#FFFFFF", "#F7FCF8", "#FFFFFF", "#E9F4EC", "#D6ECDB", "#EEF6EF", "#CDE3D2", "#CDE3D2"),

        new DesignPalette(
            "Gün Batımı", "Sıcak koyu kızıl-kahve zemin, mercan ve altın vurgular.",
            "#FF6B4A", "#FFB020",
            "#120C0A", "#170E0B", "#1D1210", "#1A100D", "#271815", "#35201B", "#452A22", "#0D0807", "#2E1C17", "#3B241D",
            "#FDF3EC", "#F8E7DA", "#FFFFFF", "#FFF8F3", "#FFFFFF", "#FBEEE4", "#F7DFCC", "#FAF0E8", "#EED8C7", "#EED8C7"),

        new DesignPalette(
            "Kum", "Toprak tonlu koyu zemin, sıcak kum sarısı vurgular.",
            "#E0A45C", "#9CC5A1",
            "#12100C", "#171410", "#1C1813", "#191510", "#262119", "#332C21", "#43392B", "#0D0B08", "#2E281E", "#3A3226",
            "#F7F2E8", "#EFE7D8", "#FFFDF9", "#FBF7EF", "#FFFFFF", "#F5EDDF", "#EBDFC7", "#F4EEE2", "#E2D7C2", "#E2D7C2"),

        new DesignPalette(
            "Buz", "Soğuk gri-mavi zemin, buz mavisi vurgular.",
            "#7DD3FC", "#A5B4FC",
            "#0C1016", "#101620", "#141C28", "#121923", "#1A2433", "#223044", "#2A3C56", "#0A0E14", "#1E2A3B", "#29384E",
            "#F4F7FA", "#E8EEF5", "#FFFFFF", "#FAFCFE", "#FFFFFF", "#EDF3F9", "#DCE9F5", "#EEF3F8", "#D5E0EC", "#D5E0EC")
    };

    private static readonly Color DarkTextMain = Color.Parse("#F1F4F9");
    private static readonly Color DarkTextSoft = Color.Parse("#C4CDDB");
    private static readonly Color DarkTextMuted = Color.Parse("#8894A6");
    private static readonly Color DarkTextFaint = Color.Parse("#6A7688");

    private static readonly Color LightTextMain = Color.Parse("#121722");
    private static readonly Color LightTextSoft = Color.Parse("#33405A");
    private static readonly Color LightTextMuted = Color.Parse("#5D6B82");
    private static readonly Color LightTextFaint = Color.Parse("#6E7B90");

    public static bool IsDark { get; private set; } = true;

    /// <summary>Şu an etkin tasarımın vurgu rengi (vurgu seçimi "Tasarım" ise kullanılır).</summary>
    public static DesignPalette CurrentDesign { get; private set; } = Designs[0];

    public static void ApplyTheme(bool dark)
    {
        IsDark = dark;
        if (Application.Current is not { } app) return;

        var variant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        app.RequestedThemeVariant = variant;
        if (app.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            foreach (var window in desktop.Windows) window.RequestedThemeVariant = variant;
        }
    }

    /// <summary>Hazır bir tasarımın paletini koyu veya açık mod için uygular.</summary>
    public static void ApplyDesign(string? designName, bool dark)
    {
        CurrentDesign = Designs.FirstOrDefault(d => d.Name.Equals(designName, StringComparison.OrdinalIgnoreCase)) ?? Designs[0];
        if (Application.Current is not { } app) return;

        var d = CurrentDesign;

        SetBrush(app, "AppBg", dark ? d.DarkBg : d.LightBg);
        SetBrush(app, "SideBg", dark ? d.DarkSide : d.LightSide);
        SetBrush(app, "PanelBg", dark ? d.DarkPanel : d.LightPanel);
        SetBrush(app, "PanelBg2", dark ? d.DarkPanel2 : d.LightPanel2);
        SetBrush(app, "CardBg", dark ? d.DarkCard : d.LightCard);
        SetBrush(app, "CardHover", dark ? d.DarkHover : d.LightHover);
        SetBrush(app, "CardSel", dark ? d.DarkSel : d.LightSel);
        SetBrush(app, "CardInset", dark ? d.DarkInset : d.LightInset);
        SetBrush(app, "LineBrush", dark ? d.DarkLine : d.LightLine);
        SetBrush(app, "CardLine", dark ? d.DarkCardLine : d.LightCardLine);

        app.Resources["TextMain"] = new SolidColorBrush(dark ? DarkTextMain : LightTextMain);
        app.Resources["TextSoft"] = new SolidColorBrush(dark ? DarkTextSoft : LightTextSoft);
        app.Resources["TextMuted"] = new SolidColorBrush(dark ? DarkTextMuted : LightTextMuted);
        app.Resources["TextFaint"] = new SolidColorBrush(dark ? DarkTextFaint : LightTextFaint);

        // İkincil vurgu (turkuaz/yeşil tonu) tasarımdan gelir.
        app.Resources["Accent2Brush"] = new SolidColorBrush(Color.Parse(d.Accent2));
    }

    private static void SetBrush(Application app, string key, string hex)
    {
        app.Resources[key] = new SolidColorBrush(Color.Parse(hex));
    }

    /// <summary>
    /// Vurgu rengini uygular. accentName "Tasarım" ise tasarımın kendi vurgusu kullanılır;
    /// aksi hâlde seçilen renk (Turuncu, Mor, ...) tasarımın üstüne yazılır.
    /// </summary>
    public static void ApplyAccent(string? accentName)
    {
        if (Application.Current is not { } app) return;

        Color color, color2;
        var option = Accents.FirstOrDefault(a => a.Name.Equals(accentName, StringComparison.OrdinalIgnoreCase));

        if (option is not null)
        {
            color = Color.Parse(option.Color);
            color2 = Color.Parse(option.Color2);
        }
        else
        {
            // "Tasarım" (veya bilinmeyen değer): tasarımın kendi vurgu çifti
            color = Color.Parse(CurrentDesign.Accent);
            color2 = Color.Parse(CurrentDesign.Accent2);
        }

        var soft = Color.FromArgb(IsDark ? (byte)48 : (byte)34, color.R, color.G, color.B);

        app.Resources["AccentBrush"] = new SolidColorBrush(color);
        app.Resources["AccentSoftBg"] = new SolidColorBrush(soft);
        app.Resources["AccentGradient"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(color, 0),
                new GradientStop(color2, 1)
            }
        };
        app.Resources["AccentText"] = new SolidColorBrush(ContrastText(color));
        app.Resources["SystemAccentColor"] = color;

        // Kart parıltısı (InstalledView'daki seçim paneli) vurguya göre hafifçe tonlanır.
        app.Resources["CardSheen"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(IsDark ? (byte)22 : (byte)18, color.R, color.G, color.B), 0),
                new GradientStop(Colors.Transparent, 0.5)
            }
        };
    }

    /// <summary>Vurgu rengine göre okunaklı metin rengi (buton üstü).</summary>
    private static Color ContrastText(Color c)
    {
        var luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        return luminance > 0.62 ? Color.Parse("#1A1206") : Colors.White;
    }
}

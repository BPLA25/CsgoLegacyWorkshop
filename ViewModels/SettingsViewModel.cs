using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

/// <summary>Tek bir vurgu rengi seçeneği (Ayarlar sayfasında renk kutusu olarak gösterilir).</summary>
public partial class AccentItem : ObservableObject
{
    public string Name { get; init; } = "";
    [ObservableProperty] private IBrush _brush = Brushes.Orange;
    [ObservableProperty] private bool _isActive;
}

/// <summary>Tek bir hazır tasarım (Ayarlar sayfasında mini önizlemeli kart).</summary>
public partial class DesignItem : ObservableObject
{
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public IBrush BackgroundBrush { get; init; } = Brushes.Black;
    public IBrush PanelBrush { get; init; } = Brushes.DimGray;
    public IBrush CardBrush { get; init; } = Brushes.Gray;
    public IBrush AccentBrush { get; init; } = Brushes.Orange;
    [ObservableProperty] private bool _isActive;
}

/// <summary>
/// Ayarlar sayfası: hazır tasarımlar, tema, vurgu rengi, liste/ızgara görünümü,
/// sayfa başına öğe sayısı ve önizleme. Her değişiklik anında uygulanır ve kaydedilir.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<AppSettings> _onChanged;
    private readonly Action<string> _status;

    public ObservableCollection<DesignItem> Designs { get; } = new();
    public ObservableCollection<AccentItem> Accents { get; } = new();

    [ObservableProperty] private string _selectedDesign = "Klasik";
    [ObservableProperty] private string _selectedTheme = "Koyu";
    [ObservableProperty] private string _selectedAccent = "Tasarım";
    [ObservableProperty] private string _selectedViewMode = "Liste";
    [ObservableProperty] private int _selectedPageSize = 48;
    [ObservableProperty] private bool _showListPreview = true;

    public SettingsViewModel(SettingsService settings, Action<AppSettings> onChanged, Action<string> status)
    {
        _settings = settings;
        _onChanged = onChanged;
        _status = status;

        // Hazır tasarımlar
        foreach (var palette in ThemeManager.Designs)
        {
            Designs.Add(new DesignItem
            {
                Name = palette.Name,
                Description = palette.Description,
                BackgroundBrush = palette.PreviewBackground,
                PanelBrush = palette.PreviewPanel,
                CardBrush = palette.PreviewCard,
                AccentBrush = palette.PreviewAccent,
                IsActive = palette.Name.Equals(settings.Current.Design, StringComparison.OrdinalIgnoreCase)
            });
        }

        // Vurgu renkleri: ilk seçenek "Tasarım" (tasarımın kendi vurgusu), sonra sabit renkler
        Accents.Add(new AccentItem
        {
            Name = "Tasarım",
            Brush = BuildDesignAccentBrush(),
            IsActive = string.Equals(settings.Current.Accent, "Tasarım", StringComparison.OrdinalIgnoreCase)
        });

        foreach (var option in ThemeManager.Accents)
        {
            Accents.Add(new AccentItem
            {
                Name = option.Name,
                Brush = option.PreviewBrush,
                IsActive = option.Name.Equals(settings.Current.Accent, StringComparison.OrdinalIgnoreCase)
            });
        }

        SelectedDesign = Designs.FirstOrDefault(d => d.IsActive)?.Name ?? "Klasik";
        SelectedTheme = settings.Current.Theme;
        SelectedAccent = string.IsNullOrWhiteSpace(settings.Current.Accent) ? "Tasarım" : settings.Current.Accent;
        SelectedViewMode = settings.Current.ViewMode;
        SelectedPageSize = settings.Current.PageSize;
        ShowListPreview = settings.Current.ShowListPreview;
    }

    /// <summary>"Tasarım" vurgu seçeneğinin önizlemesini etkin tasarıma göre günceller.</summary>
    public void RefreshAccentPreview()
    {
        var item = Accents.FirstOrDefault(a => a.Name == "Tasarım");
        if (item is null) return;
        item.Brush = BuildDesignAccentBrush();
    }

    private static IBrush BuildDesignAccentBrush()
    {
        var palette = ThemeManager.CurrentDesign;
        var c1 = Color.Parse(palette.Accent);
        var c2 = Color.Parse(palette.Accent2);
        return new LinearGradientBrush
        {
            StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
            EndPoint = new Avalonia.RelativePoint(1, 0, Avalonia.RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(c1, 0),
                new GradientStop(c2, 1)
            }
        };
    }

    public bool IsThemeDark => SelectedTheme == "Koyu";
    public bool IsThemeLight => SelectedTheme == "Açık";
    public bool IsViewList => SelectedViewMode == "Liste";
    public bool IsViewGrid => SelectedViewMode == "Izgara";
    public bool IsSize24 => SelectedPageSize == 24;
    public bool IsSize48 => SelectedPageSize == 48;
    public bool IsSize96 => SelectedPageSize == 96;

    partial void OnSelectedThemeChanged(string value)
    {
        OnPropertyChanged(nameof(IsThemeDark));
        OnPropertyChanged(nameof(IsThemeLight));
    }

    partial void OnSelectedViewModeChanged(string value)
    {
        OnPropertyChanged(nameof(IsViewList));
        OnPropertyChanged(nameof(IsViewGrid));
    }

    partial void OnSelectedPageSizeChanged(int value)
    {
        OnPropertyChanged(nameof(IsSize24));
        OnPropertyChanged(nameof(IsSize48));
        OnPropertyChanged(nameof(IsSize96));
    }

    [RelayCommand]
    private void SetDesign(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        SelectedDesign = name;
        foreach (var item in Designs)
            item.IsActive = item.Name.Equals(name, StringComparison.OrdinalIgnoreCase);

        // Tasarımın kendi vurgusu kullanılıyorsa önizlemeyi tazele
        RefreshAccentPreview();
        Apply("Tasarım: " + name);
    }

    [RelayCommand]
    private void SetTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme) || SelectedTheme == theme) return;
        SelectedTheme = theme;
        Apply("Tema değiştirildi: " + theme);
    }

    [RelayCommand]
    private void SetAccent(string? accent)
    {
        if (string.IsNullOrWhiteSpace(accent)) return;
        SelectedAccent = accent;
        foreach (var item in Accents)
            item.IsActive = item.Name.Equals(accent, StringComparison.OrdinalIgnoreCase);
        Apply("Vurgu rengi: " + accent);
    }

    [RelayCommand]
    private void SetViewMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode) || SelectedViewMode == mode) return;
        SelectedViewMode = mode;
        Apply("Görünüm: " + mode);
    }

    [RelayCommand]
    private void SetPageSize(string? size)
    {
        if (!int.TryParse(size, out var value)) return;
        if (SelectedPageSize == value) return;
        SelectedPageSize = value;
        Apply($"Sayfa başına {value} öğe");
    }

    partial void OnShowListPreviewChanged(bool value)
    {
        if (value == _settings.Current.ShowListPreview) return;
        Apply(value ? "Liste önizlemeleri açık." : "Liste önizlemeleri kapalı.");
    }

    /// <summary>Koyu ↔ açık tema geçişi (Ctrl+T / kenar çubuğu düğmesi).</summary>
    public void Toggle()
    {
        SelectedTheme = SelectedTheme == "Koyu" ? "Açık" : "Koyu";
        Apply("Tema: " + SelectedTheme);
    }

    /// <summary>Varsayılan görünüm ayarlarına döner (arşiv ve haritalar etkilenmez).</summary>
    [RelayCommand]
    private void ResetDefaults()
    {
        SelectedDesign = "Klasik";
        foreach (var d in Designs)
            d.IsActive = d.Name == "Klasik";

        SelectedTheme = "Koyu";
        SelectedAccent = "Tasarım";
        foreach (var a in Accents)
            a.IsActive = a.Name == "Tasarım";

        SelectedViewMode = "Liste";
        SelectedPageSize = 48;
        ShowListPreview = true;

        RefreshAccentPreview();
        Apply("Varsayılan ayarlara dönüldü.");
    }

    private void Apply(string message)
    {
        var current = _settings.Current;
        current.Design = SelectedDesign;
        current.Theme = SelectedTheme;
        current.Accent = SelectedAccent;
        current.ViewMode = SelectedViewMode;
        current.PageSize = SelectedPageSize;
        current.ShowListPreview = ShowListPreview;

        _settings.Save();
        _onChanged(current);
        _status(message);
    }
}

using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

/// <summary>Tek bir vurgu rengi seçeneği (Ayarlar sayfasında renk kutusu olarak gösterilir).</summary>
public partial class AccentItem : ObservableObject
{
    /// <summary>Kayıtlı değer (ör. "Tasarım", "Turuncu").</summary>
    public string Name { get; init; } = "";
    /// <summary>Görünen, yerelleştirilmiş ad.</summary>
    public string DisplayName => Name == "Tasarım" ? Loc.T("accent_tasarim") : Loc.T("accent_" + SearchQuery.Normalize(Name));
    [ObservableProperty] private IBrush _brush = Brushes.Orange;
    [ObservableProperty] private bool _isActive;

    public void RefreshLocalization() => OnPropertyChanged(nameof(DisplayName));
}

/// <summary>Tek bir hazır tasarım (Ayarlar sayfasında mini önizlemeli kart).</summary>
public partial class DesignItem : ObservableObject
{
    public string Name { get; init; } = "";
    public string DisplayName => Loc.T("design_" + Name);
    public string Description => Loc.T("designDesc_" + Name);
    public IBrush BackgroundBrush { get; init; } = Brushes.Black;
    public IBrush PanelBrush { get; init; } = Brushes.DimGray;
    public IBrush CardBrush { get; init; } = Brushes.Gray;
    public IBrush AccentBrush { get; init; } = Brushes.Orange;
    [ObservableProperty] private bool _isActive;

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(Description));
    }
}

/// <summary>Dil seçeneği (Ayarlar sayfasındaki açılır liste).</summary>
public sealed class LanguageItem
{
    public string Code { get; init; } = "system";
    public string DisplayName { get; init; } = "";
    public override string ToString() => DisplayName;
}

/// <summary>
/// Ayarlar sayfası: dil, hazır tasarımlar, tema, vurgu rengi, görünüm, sayfa başına öğe, önizleme,
/// güncelleme (otomatik + elle denetim) ve Hakkında bölümü. Her değişiklik anında uygulanır ve kaydedilir.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<AppSettings> _onChanged;
    private readonly Action<string> _status;
    private readonly UpdateService _updates;

    public ObservableCollection<DesignItem> Designs { get; } = new();
    public ObservableCollection<AccentItem> Accents { get; } = new();
    public ObservableCollection<LanguageItem> Languages { get; } = new();

    [ObservableProperty] private DesignItem? _selectedDesign;
    [ObservableProperty] private LanguageItem? _selectedLanguage;
    [ObservableProperty] private string _selectedTheme = "Koyu";
    [ObservableProperty] private string _selectedAccent = "Tasarım";
    [ObservableProperty] private string _selectedViewMode = "Liste";
    [ObservableProperty] private int _selectedPageSize = 48;
    [ObservableProperty] private bool _showListPreview = true;
    [ObservableProperty] private bool _autoUpdate = true;

    [ObservableProperty] private bool _isCheckingUpdate;
    [ObservableProperty] private string _updateInfo = "";
    [ObservableProperty] private double _updateProgress;
    [ObservableProperty] private bool _showUpdateProgress;

    public string AppVersion => "v" + AppInfo.Version;
    public string AppTitle => Loc.T("appTitle");
    public string AboutText => Loc.T("aboutText");
    public string AboutRights => Loc.T("aboutRights");

    public SettingsViewModel(SettingsService settings, UpdateService updates, Action<AppSettings> onChanged, Action<string> status)
    {
        _settings = settings;
        _updates = updates;
        _onChanged = onChanged;
        _status = status;

        // Dil seçenekleri
        foreach (var lang in Loc.Languages)
        {
            Languages.Add(new LanguageItem
            {
                Code = lang.Code,
                DisplayName = lang.Code == "system" ? Loc.T("langSystem") : lang.NativeName
            });
        }
        SelectedLanguage = Languages.FirstOrDefault(l => l.Code == settings.Current.Language) ?? Languages[0];

        // Hazır tasarımlar
        foreach (var palette in ThemeManager.Designs)
        {
            Designs.Add(new DesignItem
            {
                Name = palette.Name,
                BackgroundBrush = palette.PreviewBackground,
                PanelBrush = palette.PreviewPanel,
                CardBrush = palette.PreviewCard,
                AccentBrush = palette.PreviewAccent,
                IsActive = palette.Name.Equals(settings.Current.Design, StringComparison.OrdinalIgnoreCase)
            });
        }
        SelectedDesign = Designs.FirstOrDefault(d => d.IsActive) ?? Designs[0];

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

        SelectedTheme = settings.Current.Theme;
        SelectedAccent = string.IsNullOrWhiteSpace(settings.Current.Accent) ? "Tasarım" : settings.Current.Accent;
        SelectedViewMode = settings.Current.ViewMode;
        SelectedPageSize = settings.Current.PageSize;
        ShowListPreview = settings.Current.ShowListPreview;
        AutoUpdate = settings.Current.AutoUpdate;
    }

    /// <summary>Dil değişince seçenek adlarını (dil, tasarım, vurgu) yeniden duyurur.</summary>
    public void RefreshLocalization()
    {
        var previous = SelectedLanguage;
        var items = Languages.ToList();
        Languages.Clear();
        foreach (var lang in Loc.Languages)
        {
            Languages.Add(new LanguageItem
            {
                Code = lang.Code,
                DisplayName = lang.Code == "system" ? Loc.T("langSystem") : lang.NativeName
            });
        }
        SelectedLanguage = Languages.FirstOrDefault(l => l.Code == previous?.Code) ?? Languages[0];

        foreach (var d in Designs) d.RefreshLocalization();
        foreach (var a in Accents) a.RefreshLocalization();

        OnPropertyChanged(nameof(AppTitle));
        OnPropertyChanged(nameof(AboutText));
        OnPropertyChanged(nameof(AboutRights));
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

    partial void OnSelectedLanguageChanged(LanguageItem? value)
    {
        if (value is null) return;
        if (value.Code == _settings.Current.Language) return;
        Apply(Loc.F("secLanguage") + ": " + value.DisplayName);
    }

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

    partial void OnAutoUpdateChanged(bool value)
    {
        if (value == _settings.Current.AutoUpdate) return;
        Apply(Loc.T("updateAuto"));
    }

    [RelayCommand]
    private void SetDesign(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var item = Designs.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (item is null) return;

        SelectedDesign = item;
        foreach (var d in Designs) d.IsActive = ReferenceEquals(d, item);
        RefreshAccentPreview();
        Apply(Loc.T("secDesign") + ": " + item.DisplayName);
    }

    [RelayCommand]
    private void SetTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme) || SelectedTheme == theme) return;
        SelectedTheme = theme;
        Apply(Loc.T("secTheme") + ": " + theme);
    }

    [RelayCommand]
    private void SetAccent(string? accent)
    {
        if (string.IsNullOrWhiteSpace(accent)) return;
        SelectedAccent = accent;
        foreach (var item in Accents)
            item.IsActive = item.Name.Equals(accent, StringComparison.OrdinalIgnoreCase);
        Apply(Loc.T("secAccent") + ": " + (Accents.FirstOrDefault(a => a.IsActive)?.DisplayName ?? accent));
    }

    [RelayCommand]
    private void SetViewMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode) || SelectedViewMode == mode) return;
        SelectedViewMode = mode;
        Apply(Loc.T("secView") + ": " + mode);
    }

    [RelayCommand]
    private void SetPageSize(string? size)
    {
        if (!int.TryParse(size, out var value)) return;
        if (SelectedPageSize == value) return;
        SelectedPageSize = value;
        Apply(Loc.F("secPageSize") + ": " + value);
    }

    partial void OnShowListPreviewChanged(bool value)
    {
        if (value == _settings.Current.ShowListPreview) return;
        Apply(Loc.T("secListPreview") + ": " + Loc.T(value ? "on" : "off"));
    }

    /// <summary>Koyu ↔ açık tema geçişi (Ctrl+T / kenar çubuğu düğmesi).</summary>
    public void Toggle()
    {
        SelectedTheme = SelectedTheme == "Koyu" ? "Açık" : "Koyu";
        Apply(Loc.T("secTheme") + ": " + SelectedTheme);
    }

    // ---------- Güncelleme ----------

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        if (IsCheckingUpdate) return;

        IsCheckingUpdate = true;
        ShowUpdateProgress = false;
        UpdateProgress = 0;
        UpdateInfo = Loc.T("updateChecking");
        _status(Loc.T("updateChecking"));

        try
        {
            var result = await _updates.CheckAndInstallAsync(text =>
            {
                UpdateInfo = text;
                _status(text);
                if (text.StartsWith("%") || text.Contains("%"))
                {
                    // yüzdeyi ayıkla (güncelleme ilerlemesi)
                    var i = text.IndexOf('%');
                    if (i >= 0 && i + 1 < text.Length)
                    {
                        var sb = new System.Text.StringBuilder();
                        foreach (var ch in text[(i + 1)..])
                        {
                            if (char.IsDigit(ch)) sb.Append(ch); else break;
                        }
                        if (double.TryParse(sb.ToString(), out var p))
                        {
                            ShowUpdateProgress = true;
                            UpdateProgress = p;
                        }
                    }
                }
            });

            switch (result.Outcome)
            {
                case UpdateOutcome.UpToDate:
                    UpdateInfo = Loc.F("updateUpToDate", result.Version);
                    break;
                case UpdateOutcome.Restarting:
                    UpdateInfo = Loc.F("updateRestarting", result.Version);
                    break;
                case UpdateOutcome.Error:
                    UpdateInfo = result.Error ?? Loc.F("updateError", "");
                    break;
            }
        }
        finally
        {
            IsCheckingUpdate = false;
            ShowUpdateProgress = false;
        }
    }

    // ---------- Hakkında ----------

    [RelayCommand]
    private void OpenGithub()
    {
        try { Process.Start(new ProcessStartInfo(AppInfo.GitHubUrl) { UseShellExecute = true }); }
        catch (Exception) { /* yoksay */ }
    }

    [RelayCommand]
    private void OpenLicense()
    {
        try { Process.Start(new ProcessStartInfo(AppInfo.LicenseUrl) { UseShellExecute = true }); }
        catch (Exception) { /* yoksay */ }
    }

    [RelayCommand]
    private void OpenErrorLog()
    {
        var logFile = Path.Combine(AppContext.BaseDirectory, "Data", "crash.log");
        if (!File.Exists(logFile) || new FileInfo(logFile).Length == 0)
        {
            _status(Loc.T("aboutLogEmpty"));
            return;
        }

        try { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{logFile}\"") { UseShellExecute = true }); }
        catch (Exception) { /* yoksay */ }
    }

    /// <summary>Varsayılan görünüm ayarlarına döner (arşiv ve haritalar etkilenmez).</summary>
    [RelayCommand]
    private void ResetDefaults()
    {
        var first = Designs.FirstOrDefault(d => d.Name == "Klasik") ?? Designs[0];
        SelectedDesign = first;
        foreach (var d in Designs) d.IsActive = ReferenceEquals(d, first);

        SelectedTheme = "Koyu";
        SelectedAccent = "Tasarım";
        foreach (var a in Accents)
            a.IsActive = a.Name == "Tasarım";

        SelectedViewMode = "Liste";
        SelectedPageSize = 48;
        ShowListPreview = true;
        AutoUpdate = true;

        RefreshAccentPreview();
        Apply(Loc.T("resetHint"));
    }

    private void Apply(string message)
    {
        var current = _settings.Current;
        current.Language = SelectedLanguage?.Code ?? "system";
        current.Design = SelectedDesign?.Name ?? "Klasik";
        current.Theme = SelectedTheme;
        current.Accent = SelectedAccent;
        current.ViewMode = SelectedViewMode;
        current.PageSize = SelectedPageSize;
        current.ShowListPreview = ShowListPreview;
        current.AutoUpdate = AutoUpdate;

        _settings.Save();
        _onChanged(current);
        _status(message);
    }
}

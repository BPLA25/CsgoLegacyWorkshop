using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public WorkshopViewModel Workshop { get; }
    public InstalledViewModel Installed { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private ObservableObject _currentPage;
    [ObservableProperty] private string _navTitle = "Atölye Haritaları";
    [ObservableProperty] private string _statusMessage = "Hazır.";
    [ObservableProperty] private bool _isDarkTheme = true;
    [ObservableProperty] private string _legacyInfo = "";
    [ObservableProperty] private bool _isWorkshopActive = true;
    [ObservableProperty] private bool _isInstalledActive;
    [ObservableProperty] private bool _isSettingsActive;

    public string LegacyStateText => LegacyInfo.StartsWith("Legacy bulundu") ? "CS:GO Legacy bulundu" : "CS:GO Legacy bulunamadı";

    /// <summary>Kenar çubuğu logosunun altındaki sürüm etiketi: "v1.0.0 • CS:GO Legacy".</summary>
    public string AppVersionText { get; } = $"v{GetAppVersion()} • CS:GO Legacy";

    public static string GetAppVersion()
    {
        var assembly = typeof(MainViewModel).Assembly;
        var info = assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            var plus = info.IndexOf('+');
            return plus > 0 ? info[..plus] : info;
        }

        var version = assembly.GetName().Version;
        return version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
    }

    public MainViewModel(
        SteamPaths paths, WorkshopClient client, WorkshopInstaller installer,
        InstalledMapService maps, LegacyArchiveService archive, SettingsService settingsService)
    {
        Workshop = new WorkshopViewModel(client, installer, maps, paths, archive, SetStatus);
        Installed = new InstalledViewModel(maps, paths, SetStatus);
        Settings = new SettingsViewModel(settingsService, ApplySettings, SetStatus);

        Workshop.InstalledChanged += () => Installed.Refresh();

        // Bellek koruması uyarılarını durum çubuğuna yansıt.
        MemoryGuard.MemoryWarning += message => SetStatus(message);

        _currentPage = Workshop;

        LegacyInfo = paths.IsFound
            ? "Legacy bulundu: " + paths.MapsFolder
            : "CS:GO Legacy bulunamadı (csgo.exe / csgo\\maps aranıyor)";
        OnPropertyChanged(nameof(LegacyStateText));

        // Kayıtlı görünüm tercihlerini uygula (tema, vurgu, görünüm, sayfa boyutu).
        ApplySettings(settingsService.Current);

        Installed.Refresh();
        Workshop.SearchFromFirstPageCommand.Execute(null);
    }

    /// <summary>Ayarlar değiştiğinde (veya açılışta) tüm görünüm tercihlerini uygular.</summary>
    private void ApplySettings(AppSettings settings)
    {
        IsDarkTheme = !string.Equals(settings.Theme, "Açık", StringComparison.OrdinalIgnoreCase);
        ThemeManager.ApplyTheme(IsDarkTheme);
        ThemeManager.ApplyDesign(settings.Design, IsDarkTheme);
        ThemeManager.ApplyAccent(settings.Accent);
        Settings?.RefreshAccentPreview();
        Workshop.ApplySettings(settings);
    }

    private void SetStatus(string message) => Dispatcher.UIThread.Post(() => StatusMessage = message);

    [RelayCommand]
    private void SelectPage(string? page)
    {
        switch (page)
        {
            case "installed":
                CurrentPage = Installed;
                NavTitle = "Haritalarım";
                IsWorkshopActive = false;
                IsInstalledActive = true;
                IsSettingsActive = false;
                Installed.Refresh();
                break;
            case "settings":
                CurrentPage = Settings;
                NavTitle = "Ayarlar";
                IsWorkshopActive = false;
                IsInstalledActive = false;
                IsSettingsActive = true;
                break;
            default:
                CurrentPage = Workshop;
                NavTitle = "Atölye Haritaları";
                IsWorkshopActive = true;
                IsInstalledActive = false;
                IsSettingsActive = false;
                break;
        }
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        // Ayarı Settings üzerinden değiştir; ApplySettings tetiklenir ve tercih kaydedilir.
        Settings.Toggle();
    }
}

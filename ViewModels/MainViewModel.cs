using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly SteamPaths _paths;
    private readonly UpdateService _updates;

    public WorkshopViewModel Workshop { get; }
    public InstalledViewModel Installed { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private ObservableObject _currentPage;
    [ObservableProperty] private string _navTitle = "";
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private bool _isDarkTheme = true;
    [ObservableProperty] private string _legacyInfo = "";
    [ObservableProperty] private bool _isWorkshopActive = true;
    [ObservableProperty] private bool _isInstalledActive;
    [ObservableProperty] private bool _isSettingsActive;

    public string LegacyStateText => _paths.IsFound ? Loc.T("legacyFound") : Loc.T("legacyNotFound");

    /// <summary>Kenar çubuğu logosunun altındaki sürüm etiketi: "v1.1.0 • CS:GO Legacy".</summary>
    public string AppVersionText { get; } = $"v{AppInfo.Version} • CS:GO Legacy";

    public MainViewModel(
        SteamPaths paths, WorkshopClient client, WorkshopInstaller installer,
        InstalledMapService maps, LegacyArchiveService archive, SettingsService settingsService,
        FavoritesService favorites, UpdateService updates)
    {
        _paths = paths;
        _settings = settingsService;
        _updates = updates;

        Workshop = new WorkshopViewModel(client, installer, maps, paths, archive, favorites, SetStatus);
        Installed = new InstalledViewModel(maps, paths, SetStatus);
        Settings = new SettingsViewModel(settingsService, updates, ApplySettings, SetStatus);

        Workshop.InstalledChanged += () => Installed.Refresh();
        Workshop.FavoritesChanged += () => Settings.RefreshLocalization();

        // Bellek koruması uyarılarını durum çubuğuna yansıt.
        MemoryGuard.MemoryWarning += message => SetStatus(message);

        // Dil değişince tüm türetilmiş metinleri yenile.
        Loc.LanguageChanged += OnLanguageChanged;

        _currentPage = Workshop;

        // Kayıtlı görünüm tercihlerini uygula (tema, vurgu, görünüm, sayfa boyutu).
        ApplySettings(settingsService.Current);

        RefreshLocalizedTexts();
        Installed.Refresh();

        // Son açık sayfayı geri yükle (varsayılan: Atölye).
        var lastPage = settingsService.Current.LastPage;
        if (lastPage is "installed" or "settings")
            SelectPage(lastPage);
        else
            SelectPage("workshop");

        // Arşiv varsa yeniden arama yap; yoksa ilk aramayı başlat.
        Workshop.SearchFromFirstPageCommand.Execute(null);

        // Açılışta (internet varsa) sessiz güncelleme denetimi.
        if (settingsService.Current.AutoUpdate)
            _ = RunAutoUpdateAsync();
    }

    private void RefreshLocalizedTexts()
    {
        LegacyInfo = _paths.IsFound
            ? Loc.F("legacyFoundInfo", _paths.MapsFolder ?? "")
            : Loc.T("legacyNotFoundInfo");
        OnPropertyChanged(nameof(LegacyStateText));

        NavTitle = CurrentPage switch
        {
            WorkshopViewModel => Loc.T("pageWorkshop"),
            InstalledViewModel => Loc.T("pageInstalled"),
            SettingsViewModel => Loc.T("pageSettings"),
            _ => Loc.T("pageWorkshop")
        };
    }

    private void OnLanguageChanged() => Dispatcher.UIThread.Post(() =>
    {
        RefreshLocalizedTexts();
        Workshop.RefreshLocalization();
        Installed.RefreshLocalization();
        Settings.RefreshLocalization();
        StatusMessage = Loc.T("statusReady");
    });

    /// <summary>Ayarlar değiştiğinde (veya açılışta) tüm görünüm tercihlerini uygular.</summary>
    private void ApplySettings(AppSettings settings)
    {
        // Dil ilk: Loc.Apply sonrası tüm arayüz metinleri güncellenir.
        if (!string.Equals(Loc.SelectedSetting, settings.Language, StringComparison.OrdinalIgnoreCase))
            Loc.Apply(settings.Language);

        IsDarkTheme = !string.Equals(settings.Theme, "Açık", StringComparison.OrdinalIgnoreCase);
        ThemeManager.ApplyTheme(IsDarkTheme);
        ThemeManager.ApplyDesign(settings.Design, IsDarkTheme);
        ThemeManager.ApplyAccent(settings.Accent);
        Settings?.RefreshAccentPreview();
        Workshop?.ApplySettings(settings);
    }

    private void SetStatus(string message) => Dispatcher.UIThread.Post(() => StatusMessage = message);

    [RelayCommand]
    private void SelectPage(string? page)
    {
        switch (page)
        {
            case "installed":
                CurrentPage = Installed;
                NavTitle = Loc.T("pageInstalled");
                IsWorkshopActive = false;
                IsInstalledActive = true;
                IsSettingsActive = false;
                Installed.Refresh();
                break;
            case "settings":
                CurrentPage = Settings;
                NavTitle = Loc.T("pageSettings");
                IsWorkshopActive = false;
                IsInstalledActive = false;
                IsSettingsActive = true;
                break;
            default:
                CurrentPage = Workshop;
                NavTitle = Loc.T("pageWorkshop");
                IsWorkshopActive = true;
                IsInstalledActive = false;
                IsSettingsActive = false;
                break;
        }

        // Son sayfayı hatırla (yeni ayarları bozmadan).
        var pageKey = page is "installed" or "settings" ? page : "workshop";
        if (_settings.Current.LastPage != pageKey)
        {
            _settings.Current.LastPage = pageKey;
            _settings.Save();
        }
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        Settings.Toggle();
    }

    /// <summary>Açılışta sessiz güncelleme: yeni sürüm varsa indirir ve yeniden başlatır; yoksa hiçbir şey yapmaz.</summary>
    private async Task RunAutoUpdateAsync()
    {
        try
        {
            await Task.Delay(2000); // ilk arama/arşiv yüklemesi rahat geçsin
            var updates = _updates;
            var result = await updates.CheckAndInstallAsync(text => SetStatus(text));
            if (result.Outcome == UpdateOutcome.Error && !string.IsNullOrEmpty(result.Error))
            {
                // Sessiz denetimde hata kullanıcıyı rahatsız etmesin; yalnızca günlüğe yaz.
                MemoryGuard.Log("UPDATE_CHECK", null, result.Error);
            }
            else if (result.Outcome == UpdateOutcome.UpToDate)
            {
                // güncel → sessiz kal
            }
        }
        catch (Exception ex)
        {
            MemoryGuard.Log("UPDATE_CHECK", ex);
        }
    }
}

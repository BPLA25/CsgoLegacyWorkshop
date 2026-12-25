using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

/// <summary>
/// Atölye sayfası: CS2/CS:GO atölyesinde arama (Hepsi / Legacy / CS2 / Favoriler), sayfalı kart ızgarası,
/// favoriler, toplu kurulum kuyruğu ve indirme iptali.
/// </summary>
public partial class WorkshopViewModel : ObservableObject
{
    private readonly WorkshopClient _client;
    private readonly WorkshopInstaller _installer;
    private readonly InstalledMapService _maps;
    private readonly SteamPaths _paths;
    private readonly LegacyArchiveService _archive;
    private readonly FavoritesService _favorites;
    private readonly Action<string> _status;

    private CancellationTokenSource? _crawlCts;
    private CancellationTokenSource? _filterCts;
    private CancellationTokenSource? _installCts;
    private CancellationTokenSource? _queueCts;

    /// <summary>Son atölye aramasının 30'luk sayfası.</summary>
    private readonly List<WorkshopItem> _all = new();

    /// <summary>Ekrana verilen süzülmüş liste (sayfa dilimi buradan alınır).</summary>
    private List<WorkshopItem> _filtered = new();

    /// <summary>Toplu kurulum kuyruğu: eklenme sırasıyla harita ID'leri.</summary>
    private readonly List<WorkshopItem> _queue = new();

    private bool _applyingSettings;

    public ObservableCollection<WorkshopItem> Items { get; } = new();
    public ObservableCollection<string> SortOptions { get; } = new();
    private string _appliedSort = "";

    [ObservableProperty] private int _pageSize = 48;
    [ObservableProperty] private bool _isGrid;
    [ObservableProperty] private bool _showListPreview = true;

    public bool IsList => !IsGrid;
    partial void OnIsGridChanged(bool value) => OnPropertyChanged(nameof(IsList));

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _selectedSort = "Popüler";
    [ObservableProperty] private string _selectedCategory = "Hepsi";
    [ObservableProperty] private WorkshopItem? _selectedItem;
    [ObservableProperty] private int _page = 1;
    [ObservableProperty] private int _totalPages = 1;
    [ObservableProperty] private string _pageInfo = "";
    [ObservableProperty] private string _resultInfo = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private bool _isInstalling;
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private bool _progressIndeterminate = true;
    [ObservableProperty] private bool _hasProgress;
    [ObservableProperty] private int _legacyCount;
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private string _emptyHint = "";

    [ObservableProperty] private bool _archiveMode;
    [ObservableProperty] private bool _isCrawling;
    [ObservableProperty] private string _crawlInfo = "";
    [ObservableProperty] private int _crawlPercent;
    [ObservableProperty] private string _categoryInfo = "";

    /// <summary>Kuyrukta bekleyen harita sayısı (düğme etiketi için).</summary>
    [ObservableProperty] private int _queueCount;
    /// <summary>Kuyruk toplu kurulumu çalışıyor mu?</summary>
    [ObservableProperty] private bool _isQueueRunning;

    /// <summary>Kuyruk ilerlemesi: "Kuruluyor (2/5): aim_map (1/5)" gibi.</summary>
    [ObservableProperty] private string _queueInfo = "";
    [ObservableProperty] private int _queueDone;
    [ObservableProperty] private int _queueTotal;

    public event Action? InstalledChanged;
    public event Action? FavoritesChanged;

    public void ReportStatus(string message) => _status(message);

    public WorkshopViewModel(WorkshopClient client, WorkshopInstaller installer, InstalledMapService maps,
        SteamPaths paths, LegacyArchiveService archive, FavoritesService favorites, Action<string> status)
    {
        _client = client;
        _installer = installer;
        _maps = maps;
        _paths = paths;
        _archive = archive;
        _favorites = favorites;
        _status = status;

        RebuildSortOptions();
        CategoryInfo = BuildArchiveSummary();
        RefreshFavoritesFlag(_archive.Items);
    }

    private void RebuildSortOptions()
    {
        var previousKey = SortKeyFor(SelectedSort);
        SortOptions.Clear();
        SortOptions.Add(Loc.T("sortPopular"));
        SortOptions.Add(Loc.T("sortTrend"));
        SortOptions.Add(Loc.T("sortNew"));

        _applyingSettings = true;
        SelectedSort = SortKeyFor(previousKey) == "trend" ? Loc.T("sortTrend")
            : SortKeyFor(previousKey) == "recent" ? Loc.T("sortNew")
            : Loc.T("sortPopular");
        _appliedSort = SelectedSort;
        _applyingSettings = false;
    }

    private static string SortKeyFor(string? localizedSort)
    {
        if (localizedSort == Loc.T("sortTrend")) return "trend";
        if (localizedSort == Loc.T("sortNew")) return "recent";
        return "toprated";
    }

    // ---------- Ayarlar (dil değişince veya Ayarlar'dan) ----------

    public void ApplySettings(AppSettings settings)
    {
        _applyingSettings = true;
        IsGrid = string.Equals(settings.ViewMode, "Izgara", StringComparison.OrdinalIgnoreCase);
        ShowListPreview = settings.ShowListPreview;

        var newSize = settings.PageSize <= 0 ? 48 : settings.PageSize;
        if (PageSize != newSize)
        {
            PageSize = newSize;
            Page = 1;
        }

        _applyingSettings = false;

        if (ArchiveMode) ApplyArchiveFilter();
        else
        {
            UpdatePageSlice();
            BuildInfoTexts();
        }
    }

    /// <summary>Dil değiştiğinde türetilmiş metinleri ve hata mesajlarını yeniler.</summary>
    public void RefreshLocalization()
    {
        RebuildSortOptions();
        OnPropertyChanged(nameof(CategoryLegacyText));
        OnPropertyChanged(nameof(CategoryFavText));
        OnPropertyChanged(nameof(QueueText));
        BuildInfoTexts();
        RefreshItemBadges();
    }

    private void RefreshItemBadges()
    {
        // Kartlardaki "KURULU/KUYRUKTA" gibi öğe üstü metinler XAML'de Localize markup ile çözülür;
        // burada yalnızca liste metinleri yenilenir.
        OnPropertyChanged(nameof(Items));
    }

    // ---------- Sayfalama ----------

    public bool CanPrev => Page > 1 && !IsBusy;
    public bool CanNext => Page < TotalPages && !IsBusy;
    public string PageLabel => $"{Page} / {Math.Max(1, TotalPages)}";

    private void NotifyPager()
    {
        OnPropertyChanged(nameof(CanPrev));
        OnPropertyChanged(nameof(CanNext));
        OnPropertyChanged(nameof(PageLabel));
    }

    partial void OnIsBusyChanged(bool value)
    {
        NotifyPager();
        OnPropertyChanged(nameof(SortEnabled));
    }

    partial void OnPageChanged(int value) => NotifyPager();
    partial void OnTotalPagesChanged(int value) => NotifyPager();

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (IsBusy || Page >= TotalPages) return;

        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            Page++;
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }

        Page++;
        await RunSearchAsync();
    }

    [RelayCommand]
    private async Task PrevPageAsync()
    {
        if (IsBusy || Page <= 1) return;

        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            Page--;
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }

        Page--;
        await RunSearchAsync();
    }

    [RelayCommand]
    private async Task FirstPageAsync()
    {
        if (IsBusy || Page <= 1) return;
        Page = 1;
        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }
        await RunSearchAsync();
    }

    [RelayCommand]
    private async Task LastPageAsync()
    {
        if (IsBusy || Page >= TotalPages) return;
        Page = TotalPages;
        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }
        await RunSearchAsync();
    }

    // ---------- Sıralama ----------

    public bool IsSortPopular => SortKeyFor(SelectedSort) == "toprated";
    public bool IsSortTrend => SortKeyFor(SelectedSort) == "trend";
    public bool IsSortRecent => SortKeyFor(SelectedSort) == "recent";

    public bool SortEnabled => !ArchiveMode && SelectedCategory != "Favoriler" && !IsBusy;

    partial void OnSelectedSortChanged(string value)
    {
        OnPropertyChanged(nameof(IsSortPopular));
        OnPropertyChanged(nameof(IsSortTrend));
        OnPropertyChanged(nameof(IsSortRecent));

        if (_applyingSettings || string.IsNullOrEmpty(value) || value == _appliedSort) return;
        _appliedSort = value;

        Avalonia.Threading.Dispatcher.UIThread.Post(async () => await ApplySortChangeAsync());
    }

    private async Task ApplySortChangeAsync()
    {
        Page = 1;

        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            ApplyArchiveFilter();
            return;
        }

        await RunSearchAsync();
    }

    [RelayCommand]
    private async Task SetSortAsync(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort) || SelectedSort == sort) return;
        SelectedSort = sort;
        Page = 1;

        if (ArchiveMode || SelectedCategory == "Favoriler")
        {
            ApplyArchiveFilter();
            return;
        }

        await RunSearchAsync();
    }

    // ---------- Kategori (Hepsi / Legacy / CS2 / Favoriler) ----------

    public bool IsCategoryAll => SelectedCategory == "Hepsi";
    public bool IsCategoryLegacy => SelectedCategory == "Legacy";
    public bool IsCategoryCs2 => SelectedCategory == "CS2";
    public bool IsCategoryFav => SelectedCategory == "Favoriler";

    public string CategoryLegacyText => _archive.Items.Count > 0
        ? Loc.F("catLegacy", _archive.Items.Count)
        : Loc.T("catLegacyEmpty");

    public string CategoryFavText => _favorites.Count > 0 ? $"{Loc.T("catFav")} ({_favorites.Count})" : Loc.T("catFav");

    [RelayCommand]
    private void SetCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category) || SelectedCategory == category) return;
        SelectedCategory = category;
    }

    partial void OnSelectedCategoryChanged(string value)
    {
        OnPropertyChanged(nameof(IsCategoryAll));
        OnPropertyChanged(nameof(IsCategoryLegacy));
        OnPropertyChanged(nameof(IsCategoryCs2));
        OnPropertyChanged(nameof(IsCategoryFav));
        OnPropertyChanged(nameof(SortEnabled));

        Page = 1;

        if (value == "Legacy")
        {
            ArchiveMode = true;
            ApplyArchiveFilter();

            if (!_archive.IsComplete && !IsCrawling)
                _ = CrawlLegacyAsync(restart: false);
        }
        else if (value == "Favoriler")
        {
            ArchiveMode = false;
            ApplyFavoritesFilter();
        }
        else
        {
            ArchiveMode = false;
            if (_all.Count == 0 && !IsBusy) _ = RunSearchAsync();
            else ApplySearchFilter();
        }
    }

    partial void OnSelectedItemChanged(WorkshopItem? value)
    {
        ResultInfo = value is null ? "" : value.Description.Length > 220 ? value.Description[..220] + "…" : value.Description;
        OnPropertyChanged(nameof(CanInstall));
        OnPropertyChanged(nameof(HasSelection));
    }

    public bool CanInstall => SelectedItem is { IsLegacy: true } && !IsBusy;
    public bool HasSelection => SelectedItem is not null;

    /// <summary>İndirme sırasında "İptal" düğmesinin görünürlüğü.</summary>
    public bool ShowCancelInstall => IsInstalling;

    partial void OnIsInstallingChanged(bool value) => OnPropertyChanged(nameof(ShowCancelInstall));

    // ---------- Arama metni (URL algılama + Legacy arşivinde canlı filtre) ----------

    partial void OnSearchTextChanged(string value)
    {
        if (WorkshopClient.ExtractWorkshopId(value) is not null)
        {
            _filterCts?.Cancel();
            var urlCts = new CancellationTokenSource();
            _filterCts = urlCts;
            _ = DebouncedOpenUrlAsync(urlCts.Token);
            return;
        }

        if (!ArchiveMode) return;

        _filterCts?.Cancel();
        var cts = new CancellationTokenSource();
        _filterCts = cts;
        _ = DebouncedLocalFilterAsync(cts.Token);
    }

    private async Task DebouncedLocalFilterAsync(CancellationToken token)
    {
        try { await Task.Delay(280, token); }
        catch (OperationCanceledException) { return; }
        if (token.IsCancellationRequested) return;

        Page = 1;
        ApplyArchiveFilter();
    }

    private async Task DebouncedOpenUrlAsync(CancellationToken token)
    {
        try { await Task.Delay(450, token); }
        catch (OperationCanceledException) { return; }
        if (token.IsCancellationRequested) return;

        await OpenFromUrlAsync();
    }

    /// <summary>Arama kutusundaki atölye bağlantısından (veya ID'den) tek haritayı getirir ve seçer.</summary>
    [RelayCommand]
    private async Task OpenFromUrlAsync()
    {
        var id = WorkshopClient.ExtractWorkshopId(SearchText);
        if (id is null)
        {
            _status(Loc.T("searchNone"));
            return;
        }

        if (IsBusy) return;
        IsBusy = true;
        try
        {
            _status(Loc.T("scanningWorkshop"));
            var item = await _client.GetByIdAsync(id);

            if (item is null)
            {
                _status(Loc.F("workshopReadError", id));
                return;
            }

            item.IsFavorite = _favorites.Contains(item.Id);
            item.IsQueued = IsQueued(item.Id);

            _all.Clear();
            _all.Add(item);
            _filtered = _all;

            ArchiveMode = false;
            SelectedCategory = "Hepsi";
            Page = 1;
            TotalPages = 1;
            UpdatePageSlice();
            BuildInfoTexts();
            SelectedItem = item;

            _status(item.IsLegacy ? Loc.F("instDone", item.Title) : Loc.F("instCs2Only", item.Title));
            if (item.IsLegacy) _status(Loc.F("workshopReadCount", 1, 1));
        }
        catch (Exception ex)
        {
            _status(Loc.F("workshopReadError", ex.Message));
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanInstall));
            NotifyPager();
        }
    }

    // ---------- Legacy arşiv taraması ----------

    private string BuildArchiveSummary()
    {
        if (_archive.Items.Count == 0) return Loc.T("archiveEmptySummary");

        var date = _archive.UpdatedAt.ToString("dd.MM.yyyy HH:mm");
        return _archive.IsComplete
            ? Loc.F("archiveCompleteSummary", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages, date)
            : Loc.F("archiveProgressSummary", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages);
    }

    [RelayCommand]
    private async Task CrawlLegacyAsync() => await CrawlLegacyAsync(restart: false);

    [RelayCommand]
    private async Task RestartCrawlAsync() => await CrawlLegacyAsync(restart: true);

    private async Task CrawlLegacyAsync(bool restart)
    {
        if (IsCrawling) return;

        IsCrawling = true;
        _crawlCts = new CancellationTokenSource();

        if (restart || _archive.IsComplete)
        {
            _archive.Reset();
            restart = true;
        }

        var startPage = restart ? 1 : Math.Max(1, _archive.NextMissingPage);
        CrawlInfo = restart ? Loc.T("crawlStartingRestart") : Loc.F("crawlStartingResume", startPage);
        CrawlPercent = 0;
        _status(Loc.T("scanningWorkshop"));
        ApplyArchiveFilter();

        try
        {
            await _archive.CrawlAllAsync(startPage, (scanned, total, found) =>
            {
                CrawlPercent = total > 0 ? (int)(scanned * 100.0 / total) : 0;
                CrawlInfo = total > 0
                    ? Loc.F("crawlProgress", scanned, total, CrawlPercent, found)
                    : Loc.F("crawlProgressNoTotal", scanned, found);
                CategoryInfo = BuildArchiveSummary();
                OnPropertyChanged(nameof(CategoryLegacyText));
            }, _crawlCts.Token);

            RefreshFavoritesFlag(_archive.Items);
            ApplyArchiveFilter();
            _status(_archive.IsComplete
                ? Loc.F("crawlDone", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages)
                : Loc.F("crawlStopped", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages));
        }
        catch (OperationCanceledException)
        {
            _archive.Save();
            ApplyArchiveFilter();
            _status(Loc.F("crawlCancelled", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages));
        }
        catch (Exception ex)
        {
            _archive.Save();
            ApplyArchiveFilter();
            _status(Loc.F("crawlError", ex.Message));
        }
        finally
        {
            IsCrawling = false;
            CrawlInfo = "";
            CrawlPercent = 0;
            CategoryInfo = BuildArchiveSummary();
            OnPropertyChanged(nameof(CategoryLegacyText));
            _crawlCts?.Dispose();
            _crawlCts = null;
        }
    }

    [RelayCommand]
    private void CancelCrawl()
    {
        try { _crawlCts?.Cancel(); } catch { /* yoksay */ }
    }

    /// <summary>Atölyenin en yeni sayfalarını tarar, arşive yeni eklenen Legacy haritaları ekler (tam tarama yapmaz).</summary>
    [RelayCommand]
    private async Task CrawlRecentAsync()
    {
        if (IsCrawling) return;

        IsCrawling = true;
        _crawlCts = new CancellationTokenSource();
        CrawlPercent = 0;
        CrawlInfo = Loc.F("crawlRecentProgress", 0, 15, 0);
        _status(Loc.T("crawlRecent"));

        try
        {
            var added = await _archive.CrawlRecentAsync(15, (page, total, newCount) =>
            {
                CrawlPercent = total > 0 ? (int)(page * 100.0 / total) : 0;
                CrawlInfo = Loc.F("crawlRecentProgress", page, total, newCount);
            }, _crawlCts.Token);

            RefreshFavoritesFlag(_archive.Items);
            if (ArchiveMode) ApplyArchiveFilter();
            else OnPropertyChanged(nameof(CategoryLegacyText));

            CategoryInfo = BuildArchiveSummary();
            _status(Loc.F("crawlRecentDone", added));
        }
        catch (OperationCanceledException)
        {
            _status(Loc.F("crawlCancelled", _archive.Items.Count, _archive.ScannedPages.Count, _archive.TotalPages));
        }
        catch (Exception ex)
        {
            _status(Loc.F("crawlError", ex.Message));
        }
        finally
        {
            IsCrawling = false;
            CrawlInfo = "";
            CrawlPercent = 0;
            CategoryInfo = BuildArchiveSummary();
            OnPropertyChanged(nameof(CategoryLegacyText));
            _crawlCts?.Dispose();
            _crawlCts = null;
        }
    }

    private void MarkInstalled(IEnumerable<WorkshopItem> items)
    {
        var installedNames = _paths.IsFound
            ? _maps.GetInstalledMaps().Select(m => m.MapName).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
            item.IsInstalled = item.IsLegacy && installedNames.Contains(SanitizeMapName(item.Title));
    }

    private void RefreshFavoritesFlag(IEnumerable<WorkshopItem> items)
    {
        foreach (var item in items) item.IsFavorite = _favorites.Contains(item.Id);
    }

    // ---------- Favoriler ----------

    [RelayCommand]
    private void ToggleFavorite(WorkshopItem? item)
    {
        item ??= SelectedItem;
        if (item is null) return;

        if (_favorites.Contains(item.Id))
        {
            _favorites.Remove(item.Id);
            item.IsFavorite = false;
            _status(Loc.T("ctxAddFav") + " → " + item.Title);
        }
        else
        {
            _favorites.Add(item);
            item.IsFavorite = true;
            _status(Loc.T("ctxAddFav") + " ✓ " + item.Title);
        }

        OnPropertyChanged(nameof(CategoryFavText));
        FavoritesChanged?.Invoke();

        if (SelectedCategory == "Favoriler") ApplyFavoritesFilter();
    }

    private void ApplyFavoritesFilter()
    {
        var tokens = SearchQuery.Tokenize(SearchText);
        var favs = _favorites.GetItems();
        _filtered = tokens.Count == 0 ? favs : favs.Where(i => SearchQuery.Matches(i, tokens)).ToList();

        MarkInstalled(_filtered);
        RefreshFavoritesFlag(_filtered);
        foreach (var item in _filtered) item.IsQueued = IsQueued(item.Id);

        ArchiveMode = false;
        Page = 1;
        UpdatePageSlice();
        BuildInfoTexts();
    }

    // ---------- Toplu kurulum kuyruğu ----------

    public bool IsQueued(string id) => _queue.Any(q => q.Id == id);

    [RelayCommand]
    private void ToggleQueue(WorkshopItem? item)
    {
        item ??= SelectedItem;
        if (item is null) return;

        if (!item.IsLegacy)
        {
            _status(Loc.T("instCs2Only"));
            return;
        }

        if (IsQueued(item.Id))
        {
            _queue.RemoveAll(q => q.Id == item.Id);
            item.IsQueued = false;
        }
        else
        {
            if (!item.IsInstalled)
            {
                _queue.Add(item);
                item.IsQueued = true;
            }
        }

        QueueCount = _queue.Count;
        OnPropertyChanged(nameof(HasQueue));
    }

    public bool HasQueue => QueueCount > 0;

    /// <summary>Kuyruk düğmesinin etiketi: "Kuyruğu Kur (3)".</summary>
    public string QueueText => Loc.F("queueInstall", QueueCount);

    partial void OnQueueCountChanged(int value)
    {
        OnPropertyChanged(nameof(HasQueue));
        OnPropertyChanged(nameof(QueueText));
    }

    /// <summary>Kuyruğu iptal eder (devam eden indirme durur, o ana kadar kurulanlar kalır).</summary>
    [RelayCommand]
    private void CancelQueue()
    {
        try { _queueCts?.Cancel(); } catch { /* yoksay */ }
    }

    private void SetQueueInfo(string text)
    {
        QueueInfo = text;
        ResultInfo = text;
    }

    /// <summary>Kuyruktaki tüm haritaları sırayla indirir ve kurar.</summary>
    [RelayCommand]
    private async Task InstallQueueAsync()
    {
        if (IsQueueRunning || _queue.Count == 0) return;

        if (!_paths.IsFound || string.IsNullOrEmpty(_paths.MapsFolder))
        {
            _status(Loc.T("mapsFolderNotFound"));
            return;
        }

        IsQueueRunning = true;
        IsBusy = true;
        IsInstalling = true;
        HasProgress = true;
        ProgressIndeterminate = true;
        _queueCts = new CancellationTokenSource();
        OnPropertyChanged(nameof(CanInstall));

        var total = _queue.Count;
        QueueTotal = total;
        var ok = 0;
        var failed = 0;
        var cancelled = false;

        var snapshot = _queue.ToList();
        try
        {
            for (var i = 0; i < snapshot.Count; i++)
            {
                if (_queueCts.IsCancellationRequested) { cancelled = true; break; }

                var item = snapshot[i];
                var index = i;

                var progress = new Progress<string>(text =>
                {
                    // "İndiriliyor: %45 (...)" → yüzdeyi ayıkla; diğer mesajlar (yeniden deneme vb.) doğrudan yazılır
                    var percentIndex = text.IndexOf('%');
                    if (percentIndex >= 0)
                    {
                        var sb = new System.Text.StringBuilder();
                        foreach (var ch in text[(percentIndex + 1)..])
                        {
                            if (char.IsDigit(ch)) sb.Append(ch); else break;
                        }
                        if (double.TryParse(sb.ToString(), out var percent))
                        {
                            ProgressIndeterminate = false;
                            ProgressValue = percent;
                        }
                    }

                    SetQueueInfo($"{Loc.F("installingProgress", index + 1, total, item.Title)}  •  {text}");
                });
                var percentProgress = new Progress<double>(p => ProgressValue = p);

                SetQueueInfo(Loc.F("installingProgress", index + 1, total, item.Title));
                _status(Loc.F("installingProgress", index + 1, total, item.Title));
                ProgressValue = 0;
                ProgressIndeterminate = true;

                InstallResult result;
                try
                {
                    result = await _installer.InstallAsync(item, _paths.MapsFolder, progress, percentProgress, _queueCts.Token);
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                    break;
                }

                if (_queueCts.IsCancellationRequested) { cancelled = true; break; }

                if (result.Success)
                {
                    ok++;
                    QueueDone = ok;
                    foreach (var mapName in result.InstalledMaps) _maps.RecordWorkshopMap(mapName, item);
                    item.IsInstalled = true;
                    _queue.RemoveAll(q => q.Id == item.Id);
                    item.IsQueued = false;
                    InstalledChanged?.Invoke();
                }
                else
                {
                    failed++;
                    SetQueueInfo(result.Message);
                    _status(result.Message);
                }
            }
        }
        finally
        {
            IsQueueRunning = false;
            IsBusy = false;
            IsInstalling = false;
            HasProgress = false;
            _queueCts?.Dispose();
            _queueCts = null;
            QueueCount = _queue.Count;
            QueueInfo = "";
            OnPropertyChanged(nameof(CanInstall));
            OnPropertyChanged(nameof(HasQueue));
        }

        _status(cancelled
            ? Loc.F("queueCancelled", ok, failed)
            : Loc.F("queueDone", ok, failed));
    }

    // ---------- Filtreleme + sayfa dilimi ----------

    private void ApplyArchiveFilter()
    {
        var tokens = SearchQuery.Tokenize(SearchText);
        _filtered = tokens.Count == 0
            ? _archive.Items.ToList()
            : _archive.Items.Where(i => SearchQuery.Matches(i, tokens)).ToList();

        MarkInstalled(_filtered);
        RefreshFavoritesFlag(_filtered);
        foreach (var item in _filtered) item.IsQueued = IsQueued(item.Id);

        ArchiveMode = true;
        Page = 1;
        UpdatePageSlice();
        BuildInfoTexts();
        OnPropertyChanged(nameof(CategoryLegacyText));
    }

    private void ApplySearchFilter()
    {
        _filtered = SelectedCategory == "CS2"
            ? _all.Where(i => !i.IsLegacy).ToList()
            : _all.ToList();

        MarkInstalled(_filtered);
        RefreshFavoritesFlag(_filtered);
        foreach (var item in _filtered) item.IsQueued = IsQueued(item.Id);

        ArchiveMode = false;
        UpdatePageSlice();
        BuildInfoTexts();
    }

    private void UpdatePageSlice()
    {
        var isLocal = ArchiveMode || SelectedCategory == "Favoriler";
        if (isLocal)
        {
            var total = _filtered.Count;
            TotalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
            Page = Math.Clamp(Page, 1, TotalPages);

            Items.Clear();
            var start = (Page - 1) * PageSize;
            var end = Math.Min(start + PageSize, total);
            for (var i = start; i < end; i++) Items.Add(_filtered[i]);
        }
        else
        {
            if (Page < 1) Page = 1;
            if (TotalPages < Page) TotalPages = Page;

            Items.Clear();
            foreach (var item in _filtered) Items.Add(item);
        }

        IsEmpty = Items.Count == 0;
        NotifyPager();
    }

    private void BuildInfoTexts()
    {
        var legacyCount = _all.Count(i => i.IsLegacy);
        TotalCount = _all.Count;
        LegacyCount = legacyCount;

        if (ArchiveMode)
        {
            PageInfo = _archive.TotalPages > 0
                ? Loc.F("pageInfoArchive", _filtered.Count, _archive.ScannedPages.Count, _archive.TotalPages)
                : Loc.F("pageInfoArchiveNoScan", _filtered.Count);

            EmptyHint = IsCrawling
                ? Loc.T("emptyArchiveCrawling")
                : _archive.Items.Count == 0
                    ? Loc.T("emptyArchiveEmpty")
                    : Loc.T("emptyArchiveNoMatch");
            CategoryInfo = BuildArchiveSummary();
        }
        else if (SelectedCategory == "Favoriler")
        {
            PageInfo = $"{_filtered.Count}";
            EmptyHint = Loc.T("emptyFavorites");
        }
        else
        {
            PageInfo = Loc.F("pageInfoSearch", _filtered.Count, Page, TotalPages, legacyCount, _all.Count);
            EmptyHint = _all.Count == 0
                ? Loc.T("emptySearch")
                : SelectedCategory == "CS2"
                    ? Loc.T("emptyCs2")
                    : Loc.T("emptyGeneric");
        }
    }

    // ---------- Atölye sayfası araması ----------

    [RelayCommand]
    private async Task SearchFromFirstPageAsync()
    {
        Page = 1;

        if (WorkshopClient.ExtractWorkshopId(SearchText) is not null)
        {
            await OpenFromUrlAsync();
            return;
        }

        if (SelectedCategory == "Legacy")
        {
            ApplyArchiveFilter();
            if (!_archive.IsComplete && !IsCrawling) await CrawlLegacyAsync(restart: false);
            return;
        }

        if (SelectedCategory == "Favoriler")
        {
            ApplyFavoritesFilter();
            return;
        }

        await RunSearchAsync();
    }

    private async Task RunSearchAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            _status(Loc.T("scanningWorkshop"));
            SelectedItem = null;
            ResultInfo = "";

            var sort = SortKeyFor(SelectedSort);
            var query = SearchText?.Trim() ?? "";
            var found = await _client.SearchAsync(query, sort, Page);

            var guard = 0;
            while (found.Count == 0 && Page > 1 && guard < 3)
            {
                Page--;
                guard++;
                found = await _client.SearchAsync(query, sort, Page);
            }

            _all.Clear();
            _all.AddRange(found);

            var remoteTotal = _client.LastTotalPages;
            TotalPages = remoteTotal > 0 ? remoteTotal : (found.Count > 0 ? Page + 1 : Page);

            ApplySearchFilter();
            _status(found.Count == 0
                ? Loc.T("searchNone")
                : Loc.F("workshopReadCount", _all.Count, _all.Count(i => i.IsLegacy)));
        }
        catch (Exception ex)
        {
            _all.Clear();
            _filtered.Clear();
            Items.Clear();
            IsEmpty = true;
            EmptyHint = Loc.T("workshopReadError");
            PageInfo = "";
            TotalCount = 0;
            LegacyCount = 0;
            _status(Loc.F("workshopReadError", ex.Message));
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanInstall));
        }
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = "";
        if (ArchiveMode) ApplyArchiveFilter();
        else if (SelectedCategory == "Favoriler") ApplyFavoritesFilter();
        else _ = RunSearchAsync();
    }

    // ---------- Tekil kurulum ----------

    [RelayCommand]
    private async Task InstallAsync()
    {
        var item = SelectedItem;
        if (item is null || IsBusy) return;

        if (!_paths.IsFound || string.IsNullOrEmpty(_paths.MapsFolder))
        {
            _status(Loc.T("mapsFolderNotFound"));
            return;
        }

        if (!item.IsLegacy)
        {
            _status(Loc.T("instCs2Only"));
            return;
        }

        IsBusy = true;
        IsInstalling = true;
        HasProgress = true;
        ProgressValue = 0;
        ProgressIndeterminate = true;
        ResultInfo = "";
        _installCts = new CancellationTokenSource();
        OnPropertyChanged(nameof(CanInstall));

        var progress = new Progress<string>(message =>
        {
            ResultInfo = message;
            // "İndiriliyor: %45 (...)" veya "Downloading: %45 (...)" → yüzdeyi ayıkla
            var percentIndex = message.IndexOf('%');
            if (percentIndex >= 0)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var ch in message[(percentIndex + 1)..])
                {
                    if (char.IsDigit(ch)) sb.Append(ch);
                    else break;
                }
                if (double.TryParse(sb.ToString(), out var percent))
                {
                    ProgressIndeterminate = false;
                    ProgressValue = percent;
                }
            }
            else if (!message.StartsWith("İndiriliyor") && !message.StartsWith("Downloading"))
            {
                ProgressIndeterminate = true;
            }
        });

        var percentProgress = new Progress<double>(p => ProgressValue = p);

        try
        {
            var result = await _installer.InstallAsync(item, _paths.MapsFolder, progress, percentProgress, _installCts.Token);

            ResultInfo = result.Message;
            _status(result.Message);

            if (result.Success)
            {
                foreach (var mapName in result.InstalledMaps) _maps.RecordWorkshopMap(mapName, item);
                item.IsInstalled = true;
                InstalledChanged?.Invoke();
            }
        }
        finally
        {
            IsInstalling = false;
            IsBusy = false;
            HasProgress = false;
            _installCts?.Dispose();
            _installCts = null;
            _applyingSettings = false;
            OnPropertyChanged(nameof(CanInstall));
        }
    }

    /// <summary>Devam eden indirmeyi iptal eder.</summary>
    [RelayCommand]
    private void CancelInstall()
    {
        try { _installCts?.Cancel(); } catch { /* yoksay */ }
    }

    [RelayCommand]
    private void OpenInSteam()
    {
        var item = SelectedItem;
        if (item is null) return;

        try
        {
            Process.Start(new ProcessStartInfo($"steam://url/CommunityFilePage/{item.Id}") { UseShellExecute = true });
            _status(Loc.F("openSteam") + ": " + item.Title);
        }
        catch (Exception ex)
        {
            _status(ex.Message);
        }
    }

    private static string SanitizeMapName(string title)
    {
        var name = title.Trim().ToLowerInvariant().Replace(' ', '_');
        var sb = new System.Text.StringBuilder();
        foreach (var ch in name)
            if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-') sb.Append(ch);
        return sb.ToString();
    }
}

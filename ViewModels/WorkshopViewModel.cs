using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

/// <summary>
/// Atölye sayfası: CS2/CS:GO atölyesinde arama (Hepsi / Legacy / CS2 kategorileri), sayfalı kart ızgarası ve kurulum.
/// "Legacy" kategorisinde atölyenin tamamı taranarak bulunan tüm eski CS:GO haritaları yerel olarak aranır
/// ve sayfalanır (sayfa başına 48 kart — bellek dostu).
/// </summary>
public partial class WorkshopViewModel : ObservableObject
{
    /// <summary>Sayfa başına öğe sayısı — Ayarlar'dan değiştirilebilir (24 / 48 / 96).</summary>
    [ObservableProperty] private int _pageSize = 48;

    /// <summary>Izgara (kart) görünümü — Ayarlar'dan seçilir; kapalıyken liste görünümü.</summary>
    [ObservableProperty] private bool _isGrid;

    /// <summary>Liste satırlarında küçük önizleme gösterilsin mi.</summary>
    [ObservableProperty] private bool _showListPreview = true;

    public bool IsList => !IsGrid;

    partial void OnIsGridChanged(bool value) => OnPropertyChanged(nameof(IsList));

    /// <summary>Ayarlar sayfasındaki tercihleri uygular (sayfa boyutu değişince görünüm anında yenilenir).</summary>
    public void ApplySettings(AppSettings settings)
    {
        IsGrid = string.Equals(settings.ViewMode, "Izgara", StringComparison.OrdinalIgnoreCase);
        ShowListPreview = settings.ShowListPreview;

        var newSize = settings.PageSize <= 0 ? 48 : settings.PageSize;
        if (PageSize != newSize)
        {
            PageSize = newSize;
            Page = 1;
            if (ArchiveMode) ApplyArchiveFilter();
            else
            {
                UpdatePageSlice();
                BuildInfoTexts();
            }
        }
    }

    private readonly WorkshopClient _client;
    private readonly WorkshopInstaller _installer;
    private readonly InstalledMapService _maps;
    private readonly SteamPaths _paths;
    private readonly LegacyArchiveService _archive;
    private readonly Action<string> _status;

    private CancellationTokenSource? _crawlCts;
    private CancellationTokenSource? _filterCts;

    /// <summary>Son atölye aramasının 30'luk sayfası.</summary>
    private readonly List<WorkshopItem> _all = new();

    /// <summary>Arşiv modunda aramanın süzgecinden geçen tam liste; ekrana yalnızca sayfa dilimi verilir.</summary>
    private List<WorkshopItem> _filtered = new();

    public ObservableCollection<WorkshopItem> Items { get; } = new();
    public IReadOnlyList<string> SortOptions => WorkshopClient.SortChoices;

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

    public event Action? InstalledChanged;

    public void ReportStatus(string message) => _status(message);

    public WorkshopViewModel(WorkshopClient client, WorkshopInstaller installer, InstalledMapService maps,
        SteamPaths paths, LegacyArchiveService archive, Action<string> status)
    {
        _client = client;
        _installer = installer;
        _maps = maps;
        _paths = paths;
        _archive = archive;
        _status = status;

        CategoryInfo = BuildArchiveSummary();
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

        if (ArchiveMode)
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

        if (ArchiveMode)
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

        if (ArchiveMode)
        {
            Page = 1;
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }

        Page = 1;
        await RunSearchAsync();
    }

    [RelayCommand]
    private async Task LastPageAsync()
    {
        if (IsBusy || Page >= TotalPages) return;

        if (ArchiveMode)
        {
            Page = TotalPages;
            UpdatePageSlice();
            BuildInfoTexts();
            return;
        }

        Page = TotalPages;
        await RunSearchAsync();
    }

    // ---------- Sıralama ----------

    public bool IsSortPopular => SelectedSort == "Popüler";
    public bool IsSortTrend => SelectedSort == "Trend";
    public bool IsSortRecent => SelectedSort == "Yeni";

    /// <summary>Legacy arşivinde sıralama atölye sıralamasına göre sabittir; piller devre dışı kalır.</summary>
    public bool SortEnabled => !IsCategoryLegacy && !IsBusy;

    partial void OnSelectedSortChanged(string value)
    {
        OnPropertyChanged(nameof(IsSortPopular));
        OnPropertyChanged(nameof(IsSortTrend));
        OnPropertyChanged(nameof(IsSortRecent));
    }

    [RelayCommand]
    private async Task SetSortAsync(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort) || SelectedSort == sort) return;
        SelectedSort = sort;
        Page = 1;

        if (SelectedCategory == "Legacy")
        {
            // Legacy arşivi atölye sıralamasından bağımsızdır; sadece yerel görünümü tazele.
            ApplyArchiveFilter();
            return;
        }

        await RunSearchAsync();
    }

    // ---------- Kategori (Hepsi / Legacy / CS2) ----------

    public bool IsCategoryAll => SelectedCategory == "Hepsi";
    public bool IsCategoryLegacy => SelectedCategory == "Legacy";
    public bool IsCategoryCs2 => SelectedCategory == "CS2";
    public string CategoryLegacyText => _archive.Items.Count > 0 ? $"Legacy ✓ {_archive.Items.Count}" : "Legacy ✓";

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
        OnPropertyChanged(nameof(SortEnabled));

        Page = 1;

        if (value == "Legacy")
        {
            ArchiveMode = true;
            ApplyArchiveFilter();

            // Arşiv tamamlanmamışsa arka planda kaldığı yerden devam et.
            if (!_archive.IsComplete && !IsCrawling)
                _ = CrawlLegacyAsync(restart: false);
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

    // ---------- Arama metni (Legacy modunda canlı yerel filtre + URL algılama) ----------

    partial void OnSearchTextChanged(string value)
    {
        // Atölye bağlantısı yapıştırıldıysa (veya \"id=...\" / salt sayı) anında o haritayı getir.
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

    /// <summary>
    /// Arama kutusundaki atölye bağlantısından (veya ID'den) tek haritayı Steam API'sinden çeker,
    /// kart olarak gösterir ve seçer. Böylece arama yapmadan doğrudan linkteki haritaya ulaşılır.
    /// </summary>
    [RelayCommand]
    private async Task OpenFromUrlAsync()
    {
        var id = WorkshopClient.ExtractWorkshopId(SearchText);
        if (id is null)
        {
            _status("Bağlantıda atölye ID'si bulunamadı. Örnek: https://steamcommunity.com/sharedfiles/filedetails/?id=122443683");
            return;
        }

        if (IsBusy) return;
        IsBusy = true;
        try
        {
            _status($"Atölye bağlantısı açılıyor (ID {id})...");
            var item = await _client.GetByIdAsync(id);

            if (item is null)
            {
                _status($"Atölye öğesi bulunamadı: {id}. Bağlantıyı ve internet bağlantınızı kontrol edin.");
                return;
            }

            // Sonuçları bu tek öğeyle değiştir ve kategoriden bağımsız göster.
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

            _status(item.IsLegacy
                ? $"Bağlantıdan alındı: {item.Title} — CS:GO Legacy uyumlu, 'Legacy'ye Kur' ile yükleyebilirsiniz."
                : $"Bağlantıdan alındı: {item.Title} — CS2 haritası, CS:GO Legacy'de çalışmaz.");
        }
        catch (Exception ex)
        {
            _status("Bağlantı açılamadı: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanInstall));
            NotifyPager();
        }
    }

    // ---------- Legacy arşiv taraması ----------

    private string BuildArchiveSummary() => _archive.Items.Count == 0
        ? "Arşiv henüz boş — 'Tümünü Tara' ile atölyedeki tüm Legacy haritaları toplayın."
        : _archive.IsComplete
            ? $"Tüm Legacy arşivi: {_archive.Items.Count} harita  •  {_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa  •  güncelleme {_archive.UpdatedAt:dd.MM.yyyy HH:mm}"
            : $"Tüm Legacy arşivi: {_archive.Items.Count} harita  •  {_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa tarandı (devam ediyor)";

    [RelayCommand]
    private async Task CrawlLegacyAsync() => await CrawlLegacyAsync(restart: false);

    /// <summary>Arşivi baştan tarar (tüm sayfalar).</summary>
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
        CrawlInfo = restart ? "Atölye baştan taranıyor..." : $"Kaldığı yerden devam: sayfa {startPage}...";
        CrawlPercent = 0;
        _status("Atölye taranıyor (tüm Legacy haritalar toplanıyor)...");
        ApplyArchiveFilter();

        try
        {
            await _archive.CrawlAllAsync(startPage, (scanned, total, found) =>
            {
                CrawlPercent = total > 0 ? (int)(scanned * 100.0 / total) : 0;
                CrawlInfo = total > 0
                    ? $"Taranıyor: {scanned}/{total} sayfa (%{CrawlPercent})  •  {found} Legacy harita"
                    : $"Taranıyor: sayfa {scanned}  •  {found} Legacy harita";
                CategoryInfo = BuildArchiveSummary();
                OnPropertyChanged(nameof(CategoryLegacyText));
            }, _crawlCts.Token);

            ApplyArchiveFilter();
            _status(_archive.IsComplete
                ? $"Tarama tamamlandı: {_archive.Items.Count} Legacy harita bulundu ({_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa)."
                : $"Tarama duraklatıldı: {_archive.Items.Count} Legacy harita ({_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa).");
        }
        catch (OperationCanceledException)
        {
            _archive.Save();
            ApplyArchiveFilter();
            _status($"Tarama iptal edildi: {_archive.Items.Count} Legacy harita ({_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa).");
        }
        catch (Exception ex)
        {
            _archive.Save();
            ApplyArchiveFilter();
            _status("Legacy tarama hatası: " + ex.Message);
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

    private void MarkInstalled(IEnumerable<WorkshopItem> items)
    {
        var installedNames = _paths.IsFound
            ? _maps.GetInstalledMaps().Select(m => m.MapName).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
            item.IsInstalled = item.IsLegacy && installedNames.Contains(SanitizeMapName(item.Title));
    }

    // ---------- Filtreleme + sayfa dilimi ----------

    /// <summary>Legacy arşivini arama kelimelerine göre süzer, ilk sayfaya döner ve ekrana yazar.</summary>
    private void ApplyArchiveFilter()
    {
        var tokens = SearchQuery.Tokenize(SearchText);
        _filtered = tokens.Count == 0
            ? _archive.Items.ToList()
            : _archive.Items.Where(i => SearchQuery.Matches(i, tokens)).ToList();

        MarkInstalled(_filtered);
        ArchiveMode = true;
        Page = 1;
        UpdatePageSlice();
        BuildInfoTexts();
        OnPropertyChanged(nameof(CategoryLegacyText));
    }

    /// <summary>Atölye aramasının _all listesini kategoriye göre süzer ve ekrana yazar.</summary>
    private void ApplySearchFilter()
    {
        _filtered = SelectedCategory == "CS2"
            ? _all.Where(i => !i.IsLegacy).ToList()
            : _all.ToList();

        MarkInstalled(_filtered);
        ArchiveMode = false;
        UpdatePageSlice();
        BuildInfoTexts();
    }

    /// <summary>Ekrandaki Items koleksiyonunu yalnızca geçerli sayfanın kartlarıyla doldurur (en fazla PageSize).</summary>
    private void UpdatePageSlice()
    {
        if (ArchiveMode)
        {
            var total = _filtered.Count;
            TotalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
            if (Page > TotalPages) Page = TotalPages;
            if (Page < 1) Page = 1;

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
            var pagesText = _archive.TotalPages > 0
                ? $"{_archive.ScannedPages.Count}/{_archive.TotalPages} sayfa tarandı"
                : "taranmadı";
            PageInfo = $"{_filtered.Count} Legacy harita  •  {pagesText}";

            EmptyHint = IsCrawling
                ? "Atölye taranıyor, Legacy haritalar toplanıyor... Birkaç saniye içinde liste dolmaya başlar."
                : _archive.Items.Count == 0
                    ? "Arşiv henüz boş. 'Tümünü Tara' düğmesine basarak atölyedeki tüm Legacy haritaları toplayın."
                    : "Arama kriterine uyan Legacy harita bulunamadı. Arama kutusunu temizleyince tüm arşiv görünür.";
            CategoryInfo = BuildArchiveSummary();
        }
        else
        {
            PageInfo = $"{_filtered.Count} öğe  •  sayfa {Page}/{TotalPages}  •  bu sayfada {legacyCount}/{_all.Count} eski";
            EmptyHint = _all.Count == 0
                ? "Aramanızla eşleşen harita bulunamadı. Farklı bir kelime deneyin (örn. aim, surf, bhop, de_) veya aramayı temizleyip tekrar deneyin."
                : SelectedCategory == "CS2"
                    ? "Bu sayfadaki haritaların hepsi CS:GO Legacy uyumlu; CS2 haritası yok. 'Hepsi' ya da 'Legacy' kategorisine geçin."
                    : "Sonuç yok.";
        }
    }

    // ---------- Atölye sayfası araması (Hepsi / CS2) ----------

    /// <summary>Ara düğmesi / Enter: her zaman 1. sayfadan baştan arar; bağlantı yapıştırıldıysa o haritayı açar.</summary>
    [RelayCommand]
    private async Task SearchFromFirstPageAsync()
    {
        Page = 1;

        // Arama kutusuna atölye bağlantısı (veya ID) yapıştırıldıysa doğrudan o haritayı getir.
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

        await RunSearchAsync();
    }

    private async Task RunSearchAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            _status("Atölye taranıyor...");
            SelectedItem = null;
            ResultInfo = "";

            var sort = WorkshopClient.SortKey(SelectedSort);
            var query = SearchText?.Trim() ?? "";
            var found = await _client.SearchAsync(query, sort, Page);

            // Sayfa taşmışsa (ör. son sayfadayken yeni veri azaldı) boş kalmasın diye geri sar.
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
                ? "Aramanızla eşleşen harita bulunamadı."
                : $"{_all.Count} öğe okundu ({_all.Count(i => i.IsLegacy)} tanesi CS:GO Legacy uyumlu).");
        }
        catch (Exception ex)
        {
            _all.Clear();
            _filtered.Clear();
            Items.Clear();
            IsEmpty = true;
            EmptyHint = "Atölyeye ulaşılamadı (ağ hatası). İnternet bağlantınızı kontrol edip tekrar deneyin.";
            PageInfo = "sayfa yüklenemedi";
            TotalCount = 0;
            LegacyCount = 0;
            _status("Atölye okunamadı (ağ hatası): " + ex.Message);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanInstall));
        }
    }

    /// <summary>Arama kutusunu temizler; Legacy modunda tüm arşiv, diğer modlarda varsayılan liste görünür.</summary>
    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = "";
        if (ArchiveMode) ApplyArchiveFilter();
        else _ = RunSearchAsync();
    }

    // ---------- Kurulum ----------

    [RelayCommand]
    private async Task InstallAsync()
    {
        var item = SelectedItem;
        if (item is null || IsBusy) return;

        if (!_paths.IsFound)
        {
            _status("CS:GO Legacy bulunamadı; maps klasörü yok.");
            return;
        }

        if (!item.IsLegacy)
        {
            _status("Bu öğe CS2 atölyesine ait (Source 2 VPK); CS:GO Legacy'de çalışmaz.");
            return;
        }

        IsBusy = true;
        IsInstalling = true;
        HasProgress = true;
        ProgressValue = 0;
        ProgressIndeterminate = true;
        ResultInfo = "";
        OnPropertyChanged(nameof(CanInstall));

        var progress = new Progress<string>(message =>
        {
            ResultInfo = message;
            if (message.StartsWith("İndiriliyor: %"))
            {
                var percentText = message.Split('%')[1].Split(' ')[0];
                if (double.TryParse(percentText, out var percent))
                {
                    ProgressIndeterminate = false;
                    ProgressValue = percent;
                }
            }
            else if (!message.StartsWith("İndiriliyor:"))
            {
                ProgressIndeterminate = true;
            }
        });

        var percentProgress = new Progress<double>(p => ProgressValue = p);

        try
        {
            var result = await _installer.InstallAsync(item, _paths.MapsFolder!, progress, percentProgress);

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
            OnPropertyChanged(nameof(CanInstall));
        }
    }

    [RelayCommand]
    private void OpenInSteam()
    {
        var item = SelectedItem;
        if (item is null) return;

        try
        {
            Process.Start(new ProcessStartInfo($"steam://url/CommunityFilePage/{item.Id}") { UseShellExecute = true });
            _status("Steam atölye sayfası açılıyor: " + item.Title);
        }
        catch (Exception ex)
        {
            _status("Steam açılamadı: " + ex.Message);
        }
    }

    /// <summary>Atölye başlığından olası .bsp adını tahmin eder (kurulu işaretlemesi için).</summary>
    private static string SanitizeMapName(string title)
    {
        var name = title.Trim().ToLowerInvariant().Replace(' ', '_');
        var sb = new System.Text.StringBuilder();
        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-') sb.Append(ch);
        }
        return sb.ToString();
    }
}

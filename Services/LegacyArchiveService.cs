using System.Text.Encodings.Web;
using System.Text.Json;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Atölyedeki (appid 730) TÜM Legacy uyumlu (eski CS:GO / Source 1) haritaları toplar.
/// Boş arama ile atölyenin tüm sayfaları (1000 sayfaya kadar) paralel çekilir, yalnızca
/// "file_url"ı dolu olan öğeler arşive eklenir. Arşiv her birkaç sayfada diske yazılır;
/// böylece uygulama kapansa bile "Kaldığın yerden devam et" ile sürdürülebilir.
/// </summary>
public sealed class LegacyArchiveService
{
    private readonly WorkshopClient _client;
    private readonly string _file;

    public List<WorkshopItem> Items { get; private set; } = new();
    public HashSet<int> ScannedPages { get; } = new();
    public int TotalPages { get; private set; }
    public bool IsComplete { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private const int Concurrency = 5;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public LegacyArchiveService(WorkshopClient client)
    {
        _client = client;
        _file = Path.Combine(AppContext.BaseDirectory, "Data", "legacy-archive.json");
        Load();
    }

    /// <summary>Arşivi sıfırlar (baştan tarama için). Disk kaydı da temizlenir.</summary>
    public void Reset()
    {
        Items.Clear();
        ScannedPages.Clear();
        TotalPages = 0;
        IsComplete = false;
        UpdatedAt = DateTime.Now;
    }

    public int NextMissingPage
    {
        get
        {
            for (var p = 1; p <= TotalPages; p++)
                if (!ScannedPages.Contains(p)) return p;
            return TotalPages + 1;
        }
    }

    public int RemainingPages => TotalPages <= 0 ? 0 : Math.Max(0, TotalPages - ScannedPages.Count);

    /// <summary>
    /// Tüm sayfaları (veya kalanları) tarar. startPage verilirse oradan devam eder.
    /// progress(tarananSayfa, toplamSayfa, bulunanLegacy). İptal edilirse o ana kadarki sonuç kaydedilir.
    /// </summary>
    public async Task CrawlAllAsync(
        int startPage, Action<int, int, int>? progress = null, CancellationToken ct = default)
    {
        // 1) İlk sayfadan toplam sayfa sayısını öğren (paralel istekler için gerekli)
        var first = await _client.SearchAsync("", "toprated", Math.Max(1, startPage), ct);
        if (_client.LastTotalPages > 0) TotalPages = _client.LastTotalPages;
        if (TotalPages <= 0) TotalPages = Math.Max(startPage, 1) + 1;

        var pagesToScan = Enumerable.Range(Math.Max(1, startPage), Math.Max(0, TotalPages - Math.Max(1, startPage) + 1)).ToList();
        var pageQueue = new Queue<int>(pagesToScan);
        var seenIds = new HashSet<string>(Items.Select(i => i.Id), StringComparer.OrdinalIgnoreCase);
        var scannedNow = 0;
        var lastSavedScanned = ScannedPages.Count;

        // İlk sayfa zaten çekildi
        ApplyPageItems(startPage, first, seenIds);

        var lockObj = new object();

        async Task WorkerAsync()
        {
            while (true)
            {
                int page;
                lock (lockObj)
                {
                    if (ct.IsCancellationRequested || pageQueue.Count == 0) return;
                    page = pageQueue.Dequeue();
                }

                if (page == startPage) continue;
                if (ScannedPages.Contains(page)) continue;

                try
                {
                    var items = await _client.SearchAsync("", "toprated", page, ct);
                    lock (lockObj)
                    {
                        ApplyPageItems(page, items, seenIds);
                        scannedNow++;
                        if (ScannedPages.Count - lastSavedScanned >= 10)
                        {
                            lastSavedScanned = ScannedPages.Count;
                            Save();
                        }
                    }

                    progress?.Invoke(ScannedPages.Count, TotalPages, Items.Count);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception)
                {
                    // Tek sayfa hatası tüm taramayı durdurmasın; atlanır (sonraki taramada tekrar denenir)
                    lock (lockObj)
                    {
                        ScannedPages.Remove(page);
                    }
                }

                await Task.Delay(120, ct);
            }
        }

        try
        {
            var workers = Enumerable.Range(0, Concurrency).Select(_ => WorkerAsync()).ToList();
            await Task.WhenAll(workers);
        }
        finally
        {
            IsComplete = TotalPages > 0 && ScannedPages.Count >= TotalPages;
            UpdatedAt = DateTime.Now;
            Save();
        }
    }

    /// <summary>
    /// Atölyenin en yeni sayfalarını (browsesort=recent) tarar ve arşive YENİ eklenen Legacy haritaları ekler.
    /// Tam 1000 sayfalık taramanın aksine yalnızca ilk <paramref name="maxPages"/> sayfaya bakar; mevcut arşivi,
    /// taranmış sayfa kaydını ve tamamlanma durumunu bozmaz. progress(tarananSayfa, toplamSayfa, yeniEklenenSayısı).
    /// </summary>
    public async Task<int> CrawlRecentAsync(
        int maxPages = 15, Action<int, int, int>? progress = null, CancellationToken ct = default)
    {
        var added = 0;
        var seenIds = new HashSet<string>(Items.Select(i => i.Id), StringComparer.OrdinalIgnoreCase);
        var firstNew = added;

        for (var page = 1; page <= maxPages; page++)
        {
            ct.ThrowIfCancellationRequested();

            List<WorkshopItem> items;
            try
            {
                items = await _client.SearchAsync("", "recent", page, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                // Tek sayfa hatası taramayı durdurmasın
                await Task.Delay(400, ct);
                continue;
            }

            if (items.Count == 0) break;

            foreach (var item in items)
            {
                if (!item.IsLegacy) continue;
                if (seenIds.Add(item.Id)) { Items.Add(item); added++; }
            }

            progress?.Invoke(page, maxPages, added - firstNew);

            if (_client.LastTotalPages > 0 && page >= _client.LastTotalPages) break;
            await Task.Delay(250, ct);
        }

        if (added > 0)
        {
            UpdatedAt = DateTime.Now;
            Save();
        }

        return added;
    }

    private void ApplyPageItems(int page, List<WorkshopItem> items, HashSet<string> seenIds)
    {
        ScannedPages.Add(page);
        foreach (var item in items)
        {
            if (!item.IsLegacy) continue;
            if (seenIds.Add(item.Id)) Items.Add(item);
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_file)) return;
            var dto = JsonSerializer.Deserialize<ArchiveDto>(File.ReadAllText(_file),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (dto?.Items is null) return;

            Items = dto.Items.Select(ToItem).ToList();
            TotalPages = dto.TotalPages;
            ScannedPages.Clear();
            if (dto.ScannedPagesList is not null)
                foreach (var p in dto.ScannedPagesList) ScannedPages.Add(p);
            IsComplete = dto.IsComplete;
            UpdatedAt = dto.UpdatedAt;
        }
        catch (Exception)
        {
            Items = new();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            var dto = new ArchiveDto
            {
                TotalPages = TotalPages,
                ScannedPagesList = ScannedPages.OrderBy(p => p).ToList(),
                IsComplete = IsComplete,
                UpdatedAt = UpdatedAt,
                Items = Items.Select(ToDto).ToList()
            };
            File.WriteAllText(_file, JsonSerializer.Serialize(dto, WriteOptions));
        }
        catch (Exception)
        {
            // disk hatası arşivi bozmaz; bellekteki liste kullanılmaya devam eder
        }
    }

    private static WorkshopItem ToItem(ItemDto d) => new()
    {
        Id = d.Id ?? "",
        Title = d.Title ?? "",
        Description = d.Description ?? "",
        PreviewUrl = d.PreviewUrl ?? "",
        FileUrl = d.FileUrl ?? "",
        SizeBytes = d.SizeBytes,
        Subscriptions = d.Subscriptions,
        TimeUpdated = d.TimeUpdated
    };

    private static ItemDto ToDto(WorkshopItem i) => new()
    {
        Id = i.Id,
        Title = i.Title,
        Description = i.Description,
        PreviewUrl = i.PreviewUrl,
        FileUrl = i.FileUrl,
        SizeBytes = i.SizeBytes,
        Subscriptions = i.Subscriptions,
        TimeUpdated = i.TimeUpdated
    };

    private sealed class ArchiveDto
    {
        public int TotalPages { get; set; }
        public List<int>? ScannedPagesList { get; set; }
        public bool IsComplete { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<ItemDto> Items { get; set; } = new();
    }

    private sealed class ItemDto
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? PreviewUrl { get; set; }
        public string? FileUrl { get; set; }
        public long SizeBytes { get; set; }
        public int Subscriptions { get; set; }
        public long TimeUpdated { get; set; }
    }
}

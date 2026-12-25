using System.Text.Encodings.Web;
using System.Text.Json;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Favori haritalar (Data/favorites.json). Harita bilgileri (başlık, önizleme, indirme adresi)
/// kopyalanır; böylece "Favoriler" sekmesi çevrimdışıyken de çalışır.
/// </summary>
public sealed class FavoritesService
{
    private readonly string _file;
    private List<Entry> _items = new();

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public int Count => _items.Count;

    public FavoritesService()
    {
        _file = Path.Combine(AppContext.BaseDirectory, "Data", "favorites.json");
        Load();
    }

    public bool Contains(string id) => _items.Any(i => i.Id == id);

    /// <summary>Favori listesini WorkshopItem olarak döndürür (yeni kopyalar).</summary>
    public List<WorkshopItem> GetItems() => _items.Select(ToItem).ToList();

    public void Add(WorkshopItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Id) || Contains(item.Id)) return;
        _items.Insert(0, new Entry
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            PreviewUrl = item.PreviewUrl,
            FileUrl = item.FileUrl,
            SizeBytes = item.SizeBytes,
            Subscriptions = item.Subscriptions,
            TimeUpdated = item.TimeUpdated
        });
        Save();
    }

    public void Remove(string id)
    {
        if (_items.RemoveAll(i => i.Id == id) > 0) Save();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_file)) return;
            _items = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(_file),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        }
        catch (Exception)
        {
            _items = new();
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(_items, WriteOptions));
        }
        catch (Exception)
        {
            // disk hatası uygulamayı düşürmez
        }
    }

    private static WorkshopItem ToItem(Entry e) => new()
    {
        Id = e.Id,
        Title = e.Title,
        Description = e.Description,
        PreviewUrl = e.PreviewUrl,
        FileUrl = e.FileUrl,
        SizeBytes = e.SizeBytes,
        Subscriptions = e.Subscriptions,
        TimeUpdated = e.TimeUpdated
    };

    private sealed class Entry
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string PreviewUrl { get; set; } = "";
        public string FileUrl { get; set; } = "";
        public long SizeBytes { get; set; }
        public int Subscriptions { get; set; }
        public long TimeUpdated { get; set; }
    }
}

using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

/// <summary>Legacy maps klasöründeki haritaları listeler, atölyeden kurulanları eşleştirir, siler, oyunda açar.</summary>
public sealed class InstalledMapService
{
    private readonly SteamPaths _paths;
    private readonly string _indexFile;
    private Dictionary<string, WorkshopRecord> _index = new();

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public InstalledMapService(SteamPaths paths)
    {
        _paths = paths;
        _indexFile = Path.Combine(AppContext.BaseDirectory, "Data", "installed.json");
        LoadIndex();
    }

    private void LoadIndex()
    {
        try
        {
            if (!File.Exists(_indexFile)) return;
            _index = JsonSerializer.Deserialize<Dictionary<string, WorkshopRecord>>(File.ReadAllText(_indexFile),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        }
        catch (Exception)
        {
            _index = new();
        }
    }

    private void SaveIndex()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_indexFile)!);
            File.WriteAllText(_indexFile, JsonSerializer.Serialize(_index, WriteOptions));
        }
        catch (Exception)
        {
            // diske yazılamadı; liste yine de gösterilir
        }
    }

    public void RecordWorkshopMap(string mapName, WorkshopItem item)
    {
        _index[mapName] = new WorkshopRecord
        {
            WorkshopId = item.Id,
            Title = item.Title,
            InstalledAt = DateTime.Now
        };
        SaveIndex();
    }

    public List<InstalledMap> GetInstalledMaps()
    {
        var result = new List<InstalledMap>();
        var mapsFolder = _paths.MapsFolder;
        if (string.IsNullOrEmpty(mapsFolder) || !Directory.Exists(mapsFolder)) return result;

        foreach (var file in Directory.EnumerateFiles(mapsFolder, "*.bsp"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var info = new FileInfo(file);
            _index.TryGetValue(name, out var record);

            result.Add(new InstalledMap
            {
                MapName = name,
                FilePath = file,
                SizeBytes = info.Length,
                InstalledByApp = record is not null,
                WorkshopId = record?.WorkshopId ?? "",
                Title = record?.Title ?? "",
                InstalledAt = record?.InstalledAt ?? info.LastWriteTime
            });
        }

        return result.OrderByDescending(m => m.InstalledByApp).ThenBy(m => m.MapName).ToList();
    }

    public bool DeleteMap(InstalledMap map)
    {
        try
        {
            if (File.Exists(map.FilePath)) File.Delete(map.FilePath);

            var baseName = Path.Combine(Path.GetDirectoryName(map.FilePath)!, map.MapName);
            foreach (var ext in new[] { ".nav", ".txt", ".kv" })
            {
                var sibling = baseName + ext;
                if (File.Exists(sibling)) File.Delete(sibling);
            }

            if (_index.Remove(map.MapName)) SaveIndex();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>csgo.exe'yi +map &lt;ad&gt; ile başlatır. Oyun zaten açıksa çalışmaz; konsol komutu önerilir.</summary>
    public (bool Ok, string Message) LaunchMap(InstalledMap map)
    {
        if (string.IsNullOrEmpty(_paths.CsgoExe) || !File.Exists(_paths.CsgoExe))
            return (false, "csgo.exe bulunamadı.");

        if (Process.GetProcessesByName("csgo").Length > 0)
            return (false, $"CS:GO zaten açık. Konsola şunu yazın: map {map.MapName}");

        try
        {
            Process.Start(new ProcessStartInfo(_paths.CsgoExe, $"+map {map.MapName}")
            {
                WorkingDirectory = _paths.LegacyFolder!,
                UseShellExecute = false
            });
            return (true, $"CS:GO açılıyor: map {map.MapName}");
        }
        catch (Exception ex)
        {
            return (false, "Başlatma hatası: " + ex.Message);
        }
    }

    private sealed class WorkshopRecord
    {
        public string WorkshopId { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime InstalledAt { get; set; }
    }
}

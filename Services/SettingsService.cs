using System.Text.Encodings.Web;
using System.Text.Json;
using CsgoLegacyWorkshop.Models;

namespace CsgoLegacyWorkshop.Services;

/// <summary>Data/settings.json dosyasını okuyup yazar.</summary>
public sealed class SettingsService
{
    private readonly string _file;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public AppSettings Current { get; private set; } = new();

    public SettingsService()
    {
        _file = Path.Combine(AppContext.BaseDirectory, "Data", "settings.json");
        Load();
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(_file)) return;
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_file),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (loaded is not null) Current = loaded;
        }
        catch (Exception)
        {
            Current = new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(Current, WriteOptions));
        }
        catch (Exception)
        {
            // disk hatası ayarları uygulamayı düşürmez
        }
    }
}

using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CsgoLegacyWorkshop.Models;

/// <summary>CS2/CS:GO atölyesindeki tek bir öğe (harita).</summary>
public partial class WorkshopItem : ObservableObject
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string PreviewUrl { get; set; } = "";

    /// <summary>Eski CS:GO (Source 1) öğeleri doğrudan zip indirme adresi taşır; CS2 öğelerinde boştur.</summary>
    public string FileUrl { get; set; } = "";

    public long SizeBytes { get; set; }
    public int Subscriptions { get; set; }
    public long TimeUpdated { get; set; }

    [ObservableProperty] private bool _isInstalled;

    /// <summary>Favorilere eklendi mi? (yıldız düğmesi)</summary>
    [ObservableProperty] private bool _isFavorite;

    /// <summary>Toplu kurulum kuyruğunda mı?</summary>
    [ObservableProperty] private bool _isQueued;

    private string? _searchTitle;
    private string? _searchDescription;

    /// <summary>Normalleştirilmiş başlık (yerel arama için önbelleğe alınır).</summary>
    public string SearchTitle => _searchTitle ??= SearchQuery.Normalize(Title);

    /// <summary>Normalleştirilmiş açıklama (yerel arama için önbelleğe alınır).</summary>
    public string SearchDescription => _searchDescription ??= SearchQuery.Normalize(Description);

    public bool IsLegacy => FileUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    public string SizeText => SizeBytes <= 0 ? "?" : SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / 1024.0 / 1024.0:0.0} MB"
        : $"{Math.Max(1, SizeBytes / 1024)} KB";

    public string CompatibilityText => IsLegacy ? "Legacy ✓" : "CS2 ✗";

    public string CompatibilityTip => IsLegacy
        ? "Eski CS:GO atölyesi: zip içinde .bsp var, CS:GO Legacy'de çalışır."
        : "CS2 atölyesi: Source 2 VPK'sı, CS:GO Legacy (Source 1) bu haritayı açamaz.";

    public IBrush CompatibilityBrush => IsLegacy
        ? new SolidColorBrush(Color.Parse("#3ddc84"))
        : new SolidColorBrush(Color.Parse("#ff6b6b"));

    public string MetaText => $"{SizeText}  •  {Subscriptions:N0} abone";
}

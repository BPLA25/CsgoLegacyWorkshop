namespace CsgoLegacyWorkshop.Models;

/// <summary>Legacy maps klasörüne kurulmuş .bsp haritası.</summary>
public class InstalledMap
{
    public string MapName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public long SizeBytes { get; set; }
    public string WorkshopId { get; set; } = "";
    public string Title { get; set; } = "";
    public bool InstalledByApp { get; set; }
    public DateTime InstalledAt { get; set; }

    public string SizeText => SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / 1024.0 / 1024.0:0.0} MB"
        : $"{Math.Max(1, SizeBytes / 1024)} KB";

    public string SourceText => InstalledByApp
        ? (string.IsNullOrEmpty(Title) ? CsgoLegacyWorkshop.Services.Loc.T("fromWorkshop") : CsgoLegacyWorkshop.Services.Loc.F("fromWorkshopTitled", Title))
        : CsgoLegacyWorkshop.Services.Loc.T("sourceManual");

    public string LaunchArgs => $"+map {MapName}";
}

namespace CsgoLegacyWorkshop.Services;

/// <summary>Uygulamanın kimlik bilgileri: sürüm, depo adresleri.</summary>
public static class AppInfo
{
    public const string GitHubOwner = "BPLA25";
    public const string GitHubRepo = "CsgoLegacyWorkshop";
    public const string GitHubUrl = "https://github.com/BPLA25/CsgoLegacyWorkshop";
    public const string ReleasesUrl = GitHubUrl + "/releases/latest";
    public const string LicenseUrl = GitHubUrl + "/blob/main/LICENSE";

    /// <summary>Çalışan derlemenin sürümü (ör. "1.1.0").</summary>
    public static string Version
    {
        get
        {
            var assembly = typeof(AppInfo).Assembly;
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
    }

    /// <summary>Karşılaştırma için sayısal sürüm (ör. 1.1.0).</summary>
    public static Version CurrentVersion =>
        System.Version.TryParse(Version, out var v) ? v : new System.Version(1, 0, 0);
}

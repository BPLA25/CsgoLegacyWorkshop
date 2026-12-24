using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Steam kütüphanelerini tarayıp CS:GO Legacy kurulumunu (csgo.exe + csgo\maps) bulur.
/// </summary>
public sealed class SteamPaths
{
    public string? SteamRoot { get; private set; }
    public string? LegacyFolder { get; private set; }
    public string? MapsFolder { get; private set; }
    public string? CsgoExe { get; private set; }

    public bool IsFound => !string.IsNullOrEmpty(MapsFolder) && Directory.Exists(MapsFolder);

    public SteamPaths()
    {
        Detect();
    }

    private void Detect()
    {
        SteamRoot = ReadSteamRoot();
        if (string.IsNullOrEmpty(SteamRoot)) return;

        foreach (var library in GetLibraries(SteamRoot))
        {
            var common = Path.Combine(library, "steamapps", "common");
            if (!Directory.Exists(common)) continue;

            foreach (var dir in Directory.GetDirectories(common))
            {
                var exe = Path.Combine(dir, "csgo.exe");
                var maps = Path.Combine(dir, "csgo", "maps");
                if (!File.Exists(exe) || !Directory.Exists(maps)) continue;

                // "csgo legacy" / "Counter-Strike Global Offensive" gibi klasörler; ilk bulunan Legacy kabul edilir.
                LegacyFolder = dir;
                MapsFolder = maps;
                CsgoExe = exe;
                return;
            }
        }
    }

    private static string? ReadSteamRoot()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var path = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrEmpty(path)) return path.Replace('/', '\\');
        }
        catch (Exception)
        {
            // kayıt defteri okunamadı
        }

        foreach (var fallback in new[]
                 {
                     @"C:\Program Files (x86)\Steam",
                     @"C:\Program Files\Steam"
                 })
        {
            if (File.Exists(Path.Combine(fallback, "steam.exe"))) return fallback;
        }

        return null;
    }

    private static List<string> GetLibraries(string steamRoot)
    {
        var libraries = new List<string> { steamRoot };

        try
        {
            var vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf)) return libraries;

            var text = File.ReadAllText(vdf);
            foreach (Match match in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
            {
                var path = match.Groups[1].Value.Replace(@"\\", @"\");
                if (Directory.Exists(path) && !libraries.Contains(path, StringComparer.OrdinalIgnoreCase))
                    libraries.Add(path);
            }
        }
        catch (Exception)
        {
            // vdf okunamadı; yalnızca ana kütüphane kullanılır
        }

        return libraries;
    }
}

using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace CsgoLegacyWorkshop.Services;

/// <summary>
/// Bellek koruması: yakalanmamış bellek hatalarını günlüğe yazar (çökme yerine mesaj),
/// çalışma kümesi eşiği aşılınca görsel önbelleğini boşaltır ve büyük işlemler öncesi
/// boş fiziksel RAM kontrolü yapar. "Çalıştırmayan bi koruma" için ağır işlemler
/// (büyük harita indirme) RAM yetersizse başlatılmaz.
/// </summary>
public static class MemoryGuard
{
    /// <summary>Çalışma kümesi bu değeri aşınca görsel önbelleği boşaltılır (MB).</summary>
    public const int SoftLimitMB = 700;

    /// <summary>Ağır bir işlem için sistemde en az bu kadar boş RAM kalmalı (MB).</summary>
    public const int MinFreeMemoryMB = 350;

    private static System.Threading.Timer? _timer;
    private static volatile bool _trimming;
    private static readonly string LogFile = Path.Combine(AppContext.BaseDirectory, "Data", "crash.log");

    public static event Action<string>? MemoryWarning;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx lpBuffer);

    /// <summary>Sistemde şu an kullanılabilir fiziksel RAM (MB).</summary>
    public static int GetAvailablePhysicalMB()
    {
        try
        {
            var status = new MemoryStatusEx { dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>() };
            if (GlobalMemoryStatusEx(status)) return (int)(status.ullAvailPhys / 1024 / 1024);
        }
        catch (Exception)
        {
            // yoksay
        }

        try { return (int)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024 / 1024); }
        catch (Exception) { return 0; }
    }

    /// <summary>Büyük bir işlem (indirme + çıkarma) için yeterli bellek var mı?</summary>
    public static bool CanStartHeavyOperation(long neededBytes, out string message)
    {
        var neededMB = (int)(neededBytes / 1024 / 1024);
        var availableMB = GetAvailablePhysicalMB();
        var requiredMB = neededMB + MinFreeMemoryMB;

        if (availableMB > 0 && availableMB < requiredMB)
        {
            message = $"Yetersiz bellek: bu harita için ~{neededMB} MB indirme + {MinFreeMemoryMB} MB tampon gerekir, " +
                      $"şu an boş RAM {availableMB} MB. Koruma gereği işlem başlatılmadı. " +
                      "Gereksiz uygulamaları kapatıp tekrar deneyin.";
            return false;
        }

        message = "";
        return true;
    }

    /// <summary>Uygulama açılışında çağrılır: global hata yakalayıcıları ve bellek izleyicisi kurulur.</summary>
    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            Log("UNHANDLED", args.ExceptionObject as Exception);
            MemoryWarning?.Invoke("Beklenmeyen bir hata yakalandı; uygulama çalışmaya devam ediyor.");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log("UNOBSERVED_TASK", args.Exception);
            args.SetObserved();
        };

        try
        {
            Dispatcher.UIThread.UnhandledException += (_, args) =>
            {
                Log("UI_THREAD", args.Exception);
                args.Handled = true;
                MemoryWarning?.Invoke("Arayüzde bir hata yakalandı ve atlandı: " + Short(args.Exception));
            };
        }
        catch (Exception)
        {
            // dispatcher henüz yoksa yoksay
        }

        _timer = new System.Threading.Timer(_ => MonitorTick(), null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15));
    }

    private static void MonitorTick()
    {
        if (_trimming) return;
        _trimming = true;

        try
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            var workingMB = (int)(process.WorkingSet64 / 1024 / 1024);

            if (workingMB > SoftLimitMB)
            {
                ImageCache.ClearMemory();
                GC.Collect(2, GCCollectionMode.Forced, blocking: false, compacting: true);
                Log("MEMORY_TRIM", null, $"Çalışma kümesi {workingMB} MB > {SoftLimitMB} MB; görsel önbelleği boşaltıldı.");
                MemoryWarning?.Invoke($"Bellek koruması: {workingMB} MB'a ulaşıldı, görsel önbelleği boşaltıldı.");
            }
        }
        catch (OutOfMemoryException)
        {
            ImageCache.ClearMemory();
            Log("OUT_OF_MEMORY", null, "OutOfMemoryException yakalandı; görsel önbelleği boşaltıldı.");
            MemoryWarning?.Invoke("Bellek doldu! Görsel önbelleği boşaltıldı; lütfen gereksiz uygulamaları kapatın.");
        }
        catch (Exception)
        {
            // izleme hatası uygulamayı etkilemesin
        }
        finally
        {
            _trimming = false;
        }
    }

    private static string Short(Exception ex) => ex.GetType().Name + ": " + (ex.Message.Length > 90 ? ex.Message[..90] : ex.Message);

    public static void Log(string tag, Exception? ex, string? note = null)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogFile)!);
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{tag}] {note}{(ex is null ? "" : " | " + ex)}" + Environment.NewLine;
            File.AppendAllText(LogFile, line);
        }
        catch (Exception)
        {
            // günlük yazılamazsa yoksay
        }
    }
}

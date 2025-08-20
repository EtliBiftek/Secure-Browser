using System.Configuration;
using System.Data;
using System.Windows;
using CefSharp;
using CefSharp.Wpf;
using System.IO;

namespace PifoSecureBrowser;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Reset all persisted data at startup for a fresh session every run
        try
        {
            var root = Services.AppPaths.AppDataRoot; // ensures directory exists
            if (Directory.Exists(root))
            {
                try { Directory.Delete(root, true); } catch { }
            }
            Directory.CreateDirectory(root);
            // recreate cache dir explicitly to keep Chromium happy
            Directory.CreateDirectory(Services.AppPaths.CachePath);
        }
        catch { }

        // Global exception logging
        this.DispatcherUnhandledException += (s, ex) =>
        {
            try { File.AppendAllText(Services.AppPaths.AppDataRoot + "\\error.log", DateTime.Now + " Dispatcher: " + ex.Exception + "\n"); } catch { }
            MessageBox.Show("Beklenmeyen bir hata oluştu. Ayrıntılar error.log içinde.", "Pifo Secure Browser(I guess)", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
        {
            try { File.AppendAllText(Services.AppPaths.AppDataRoot + "\\error.log", DateTime.Now + " AppDomain: " + ex.ExceptionObject + "\n"); } catch { }
        };
        TaskScheduler.UnobservedTaskException += (s, ex) =>
        {
            try { File.AppendAllText(Services.AppPaths.AppDataRoot + "\\error.log", DateTime.Now + " Task: " + ex.Exception + "\n"); } catch { }
        };

        var settings = new CefSettings
        {
            // Tüm verileri tek klasörde tutalım ve her açılışta silelim
            CachePath = Services.AppPaths.CachePath,
            PersistSessionCookies = false
        };
        // GPU hızlandırma açık kalsın (YouTube performansı için)
        // Zorla koyu tema: tüm sitelerde otomatik karanlık mod
        settings.CefCommandLineArgs.Add("enable-features", "WebContentsForceDark");
        settings.CefCommandLineArgs.Add("force-dark-mode", "1");
        settings.CefCommandLineArgs.Add("blink-settings", "forceDarkModeEnabled=true");
        // Ephemeral/incognito-like behaviour
        settings.CefCommandLineArgs.Add("incognito", "1");
        settings.CefCommandLineArgs.Add("disable-application-cache", "1");
        // Tüm kullanıcı verisinin kontrolümüz altındaki klasörde olması için
        settings.CefCommandLineArgs.Add("user-data-dir", Services.AppPaths.AppDataRoot);
        settings.LogSeverity = LogSeverity.Verbose;
        settings.LogFile = Path.Combine(Services.AppPaths.AppDataRoot, "cef.log");
        Cef.Initialize(settings, performDependencyCheck: true, browserProcessHandler: null);

        // Her başlatmada çerezleri temizle (tamamen temiz oturum)
        try
        {
            var cm = Cef.GetGlobalCookieManager();
            try { cm.DeleteCookies("", ""); } catch { }
        }
        catch { }

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            // Kapanışta da çerez temizliği uygula
            var cm = Cef.GetGlobalCookieManager();
            try { cm.DeleteCookies("", ""); } catch { }
        }
        catch { }
        Cef.Shutdown();
        // Wipe all persisted data on exit
        try
        {
            var root = Services.AppPaths.AppDataRoot;
            if (Directory.Exists(root))
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
        catch { }
        base.OnExit(e);
    }
}


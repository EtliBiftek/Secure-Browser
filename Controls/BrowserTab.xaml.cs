using System;
using System.Windows.Controls;
using CefSharp;
using CefSharp.Wpf;
using PifoSecureBrowser.Services;
using System.Windows;
using System.Windows.Input;

namespace PifoSecureBrowser.Controls
{
    public partial class BrowserTab : UserControl, IDisposable
    {
        public event EventHandler<string>? TitleChanged;
        public event EventHandler<string>? AddressChanged;

        public string? CurrentTitle { get; private set; }
        public string? CurrentAddress { get; private set; }

        private readonly HistoryService _historyService = new();
        private readonly DownloadService _downloadService = new();
        private static AdBlockService? _adBlock;
        private static bool _adBlockInitStarted = false;
        private string? _pendingInitialUrl;

        public BrowserTab()
        {
            InitializeComponent();
            // Ensure resources are released when control is removed
            this.Unloaded += (_, __) =>
            {
                try { Dispose(); } catch { }
            };

            Browser.TitleChanged += (s, e) =>
            {
                var newTitle = e.NewValue?.ToString() ?? string.Empty;
                CurrentTitle = newTitle;
                TitleChanged?.Invoke(this, newTitle);
            };

            Browser.AddressChanged += (s, e) =>
            {
                var newAddress = e.NewValue?.ToString() ?? string.Empty;
                CurrentAddress = newAddress;
                AddressChanged?.Invoke(this, newAddress);
            };

            Browser.LoadingStateChanged += (s, e) =>
            {
                if (!e.IsLoading)
                {
                    // sayfa bitti: geçmişe ekle
                    var title = CurrentTitle ?? string.Empty;
                    var url = CurrentAddress ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        _historyService.Load();
                        _historyService.Add(title, url);
                        _historyService.Save();
                        // Cosmetic filters uygula
                        try
                        {
                            var css = _adBlock?.BuildCosmeticCss(url) ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(css))
                            {
                                string js = "(function(){var s=document.getElementById('pifo-adblock-css');if(!s){s=document.createElement('style');s.id='pifo-adblock-css';document.documentElement.appendChild(s);} s.textContent=`" + css.Replace("`", "\\`") + "`;})();";
                                Browser.ExecuteScriptAsync(js);
                            }
                            var siteJs = _adBlock?.BuildSiteScript(url) ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(siteJs))
                            {
                                Browser.ExecuteScriptAsync(siteJs);
                            }
                        }
                        catch { }
                    }
                }
            };

            // İndirme yöneticisi
            var handler = new CustomDownloadHandler(_downloadService);
            Browser.DownloadHandler = handler;
            // DownloadsWindow erişebilsin
            PifoSecureBrowser.Windows.DownloadsWindow.AttachService(_downloadService);
            // Küçük indirme penceresini geri getir (popup değil, istek üzerine açılır)
            handler.OnBeforeDownloadFired += (s, item) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        var w = new PifoSecureBrowser.Windows.DownloadsWindow();
                        w.Owner = Window.GetWindow(this);
                        w.Show();
                    }
                    catch { }
                });
            };

            // AdBlock entegrasyonu (istek filtreleme)
            if (!_adBlockInitStarted)
            {
                _adBlockInitStarted = true;
                _adBlock = new AdBlockService();
                _ = _adBlock.InitializeAsync();
            }
            Browser.RequestHandler = new FilteringRequestHandler(_adBlock);
            // Pop-up'ları yeni sekme olarak aç
            // Assign LifeSpanHandler once; ensure it doesn't capture heavy context
            Browser.LifeSpanHandler = new PopupAsNewTabHandler(() => Application.Current?.MainWindow as MainWindow);

            // Ensure navigate works even if called before Chromium is initialized
            Browser.IsBrowserInitializedChanged += (s, e2) =>
            {
                if (Browser.IsBrowserInitialized && !string.IsNullOrWhiteSpace(_pendingInitialUrl))
                {
                    try { Browser.Load(_pendingInitialUrl); } catch { }
                    _pendingInitialUrl = null;
                }
            };

            // Kısayol: Ctrl+Shift+W aktif siteyi beyaz listeye al/çıkar
            Browser.PreviewKeyDown += (s, e) =>
            {
                if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.W)
                {
                    var host = string.Empty;
                    try { host = new Uri(CurrentAddress ?? "").Host; } catch { }
                    if (!string.IsNullOrEmpty(host))
                    {
                        bool currentlyWhitelisted = _adBlock?.IsWhitelisted(host) == true;
                        _adBlock?.EnableForHost(host, !currentlyWhitelisted);
                        MessageBox.Show((currentlyWhitelisted ? "Reklam engelleme yeniden etkinleştirildi: " : "Beyaz listeye eklendi: ") + host, "AdBlock", MessageBoxButton.OK, MessageBoxImage.Information);
                        e.Handled = true;
                    }
                }
            };
        }

        public void Navigate(string url)
        {
            if (CanUseBrowser()) { Browser.Load(url); }
            else { _pendingInitialUrl = url; }
        }
        public void Reload()
        {
            if (CanUseBrowser()) { Browser.Reload(); }
        }
        public bool TryReload()
        {
            if (CanUseBrowser()) { Browser.Reload(); return true; }
            return false;
        }
        public void GoBack() { if (CanUseBrowser() && Browser.CanGoBack) Browser.Back(); }
        public void GoForward() { if (CanUseBrowser() && Browser.CanGoForward) Browser.Forward(); }

        private bool CanUseBrowser()
        {
            try { return Browser != null && !Browser.IsDisposed && Browser.IsBrowserInitialized; } catch { return false; }
        }

        private bool _disposed;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { Browser?.Stop(); } catch { }
            try { Browser?.GetBrowser()?.GetHost()?.CloseBrowser(true); } catch { }
            try { Browser?.Dispose(); } catch { }
        }
    }
}

namespace PifoSecureBrowser.Controls
{
    using CefSharp;
    using System.IO;

    public class CustomDownloadHandler : IDownloadHandler
    {
        private readonly DownloadService _service;
        public CustomDownloadHandler(DownloadService service)
        {
            _service = service;
        }

        public event EventHandler<DownloadItem>? OnBeforeDownloadFired;
        public event EventHandler<DownloadItem>? OnDownloadUpdatedFired;

        public bool OnBeforeDownload(IWebBrowser chromiumWebBrowser, IBrowser browser, DownloadItem downloadItem, IBeforeDownloadCallback callback)
        {
            OnBeforeDownloadFired?.Invoke(this, downloadItem);
            string defaultPath = Path.Combine(Services.AppPaths.DownloadsDirectory, downloadItem.SuggestedFileName);
            string chosenPath = defaultPath;
            try
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = downloadItem.SuggestedFileName,
                    InitialDirectory = Services.AppPaths.DownloadsDirectory,
                    Filter = "Tüm Dosyalar|*.*"
                };
                bool? res = dlg.ShowDialog();
                if (res == true && !string.IsNullOrWhiteSpace(dlg.FileName))
                {
                    chosenPath = dlg.FileName;
                }
            }
            catch { }

            _service.StartOrUpdate(downloadItem.Id, downloadItem.SuggestedFileName, downloadItem.Url, downloadItem.TotalBytes);
            _service.UpdatePath(downloadItem.Id, chosenPath);
            if (!callback.IsDisposed)
            {
                using (callback)
                {
                    callback.Continue(chosenPath, showDialog: false);
                }
            }
            return true; // indirilebilir
        }

        public void OnDownloadUpdated(IWebBrowser chromiumWebBrowser, IBrowser browser, DownloadItem downloadItem, IDownloadItemCallback callback)
        {
            OnDownloadUpdatedFired?.Invoke(this, downloadItem);
            _service.Progress(downloadItem.Id, downloadItem.ReceivedBytes);
            if (downloadItem.IsComplete)
            {
                _service.Complete(downloadItem.Id);
            }
        }

        public bool CanDownload(IWebBrowser chromiumWebBrowser, IBrowser browser, string url, string requestMethod)
        {
            // İndirilebilir her şeyi kabul et
            return true;
        }
    }
}



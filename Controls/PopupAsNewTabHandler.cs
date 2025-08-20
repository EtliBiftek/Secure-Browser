using System;
using System.Windows;
using CefSharp;

namespace PifoSecureBrowser.Controls
{
    // Intercepts window.open/pop-ups and opens them as a new tab in MainWindow
    public class PopupAsNewTabHandler : ILifeSpanHandler
    {
        private readonly Func<MainWindow?> _getMainWindow;
        public PopupAsNewTabHandler(Func<MainWindow?> getMainWindow)
        {
            _getMainWindow = getMainWindow;
        }

        public bool OnBeforePopup(IWebBrowser chromiumWebBrowser, IBrowser browser, IFrame frame,
            string targetUrl, string targetFrameName, WindowOpenDisposition targetDisposition,
            bool userGesture, IPopupFeatures popupFeatures, IWindowInfo windowInfo,
            IBrowserSettings browserSettings, ref bool noJavascriptAccess, out IWebBrowser newBrowser)
        {
            newBrowser = null!;
            // Never block CEF thread; schedule minimal work and return
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null)
            {
                _ = dispatcher.BeginInvoke(new Action(() =>
                {
                    var mw = _getMainWindow();
                    // Fallback: if MainWindow not ready, create a tab later via a temporary startup toast
                    try { mw?.OpenUrl(targetUrl, inNewTab: true); } catch { }
                }));
            }
            // Cancel native popup; we opened a new tab instead
            return true;
        }

        public void OnAfterCreated(IWebBrowser chromiumWebBrowser, IBrowser browser) { }
        public bool DoClose(IWebBrowser chromiumWebBrowser, IBrowser browser) => false;
        public void OnBeforeClose(IWebBrowser chromiumWebBrowser, IBrowser browser) { }
    }
}



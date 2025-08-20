using CefSharp;
using CefSharp.Handler;
using PifoSecureBrowser.Services;

namespace PifoSecureBrowser.Controls
{
    public class FilteringRequestHandler : RequestHandler
    {
        private readonly AdBlockService? _adBlock;
        public FilteringRequestHandler(AdBlockService? adBlock)
        {
            _adBlock = adBlock;
        }

        protected override IResourceRequestHandler GetResourceRequestHandler(IWebBrowser chromiumWebBrowser, IBrowser browser, IFrame frame, IRequest request, bool isNavigation, bool isDownload, string requestInitiator, ref bool disableDefaultHandling)
        {
            // İndirmeleri engelleme/ele alma: CRX vb. indirirken müdahale etme
            if (isDownload)
            {
                return null;
            }
            if (!Services.ExtensionsService.Instance.IsAdBlockEnabled || _adBlock == null)
            {
                return null;
            }
            return new ResourceRequestInterceptor(_adBlock);
        }
    }
    internal class ResourceRequestInterceptor : ResourceRequestHandler
    {
        private readonly AdBlockService? _adBlock;
        public ResourceRequestInterceptor(AdBlockService? adBlock)
        {
            _adBlock = adBlock;
        }

        protected override CefReturnValue OnBeforeResourceLoad(IWebBrowser chromiumWebBrowser, IBrowser browser, IFrame frame, IRequest request, IRequestCallback callback)
        {
            try
            {
                if (!Services.ExtensionsService.Instance.IsAdBlockEnabled || _adBlock == null)
                    return CefReturnValue.Continue;

                var url = request?.Url ?? string.Empty;
                var docUrl = string.Empty;
                if (frame != null && frame.IsValid)
                {
                    try { docUrl = frame.Url ?? string.Empty; } catch { docUrl = string.Empty; }
                }

                // Never block top-level document navigations
                try
                {
                    if (request != null && request.ResourceType == ResourceType.MainFrame)
                    {
                        return CefReturnValue.Continue;
                    }
                }
                catch { }

                // Allow core Google Search resources to fix search issues, while still blocking explicit ad hosts
                try
                {
                    if (!string.IsNullOrEmpty(url))
                    {
                        var u = new System.Uri(url);
                        var host = u.Host.ToLowerInvariant();
                        // Explicit ad/track hosts will still be handled by ShouldBlock below
                        bool isCoreGoogleHost =
                            host == "www.google.com" ||
                            host.EndsWith(".google.com") ||
                            host.EndsWith(".google.com.tr") ||
                            host.EndsWith("gstatic.com") ||
                            host.EndsWith("googleusercontent.com") ||
                            host == "consent.google.com" ||
                            host == "apis.google.com" ||
                            host == "ogs.google.com" ||
                            host == "fonts.googleapis.com" ||
                            host.EndsWith("fonts.gstatic.com");

                        if (isCoreGoogleHost)
                        {
                            // Let through, unless it's clearly an ads endpoint under google domains
                            var p = u.AbsolutePath.ToLowerInvariant();
                            if (!(p.StartsWith("/pagead/") || p.Contains("/adsid/") || host.Contains("adservice")))
                            {
                                return CefReturnValue.Continue;
                            }
                        }
                    }
                }
                catch { }
                // YouTube ve ilgili alanlara izin ver (temel işlevler), yalnız belirgin reklam uçlarını engelle
                try
                {
                    var u = new System.Uri(url);
                    var host = u.Host.ToLowerInvariant();
                    var refUrl = request?.ReferrerUrl ?? string.Empty;
                    bool fromYouTube = (!string.IsNullOrEmpty(docUrl) && docUrl.Contains("youtube.com", System.StringComparison.OrdinalIgnoreCase)) ||
                                       (!string.IsNullOrEmpty(refUrl) && refUrl.Contains("youtube.com", System.StringComparison.OrdinalIgnoreCase));
                    if (fromYouTube)
                    {
                        if (host.Contains("doubleclick.net")) return CefReturnValue.Cancel;
                        // Video akışı: yalnız reklam parametreleriyle gelen istekleri kes
                        if (host.EndsWith("googlevideo.com"))
                        {
                            var q = u.Query.ToLowerInvariant();
                            if (q.Contains("oad=") || q.Contains("ctier=") || q.Contains("adformat") || q.Contains("ad_") || q.Contains("ctier%3d") || q.Contains("dur=%2d"))
                                return CefReturnValue.Cancel;
                            return CefReturnValue.Continue;
                        }
                        // YouTube çekirdek alanlarını serbest bırak
                        if (host.EndsWith("youtube.com") || host.EndsWith("ytimg.com") || host.EndsWith("ggpht.com") || host.EndsWith("googleapis.com") || host.EndsWith("gstatic.com") || host.EndsWith("googleusercontent.com"))
                            return CefReturnValue.Continue;
                    }
                }
                catch { }
                if (!string.IsNullOrEmpty(url) && _adBlock.ShouldBlock(url, docUrl))
                {
                    return CefReturnValue.Cancel;
                }
            }
            catch
            {
                // ignore filter failures
            }
            return CefReturnValue.Continue;
        }
    }
}



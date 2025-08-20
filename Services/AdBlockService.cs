using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace PifoSecureBrowser.Services
{
    public class AdBlockService
    {
        private readonly HashSet<string> _blockedHosts = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _urlContains = new();
        private readonly Dictionary<string, List<string>> _cosmeticByDomain = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _cosmeticGeneric = new();
        private readonly HashSet<string> _whitelistHosts = new(StringComparer.OrdinalIgnoreCase);
        private DateTime _lastUpdate = DateTime.MinValue;
        private readonly string _filterFile = Path.Combine(AppPaths.AppDataRoot, "filters.txt");
        private readonly string _settingsFile = Path.Combine(AppPaths.AppDataRoot, "adblock_settings.json");

        private class AdblockSettings
        {
            public bool Enabled { get; set; } = true;
            public List<string> Whitelist { get; set; } = new();
        }
        private AdblockSettings _settings = new();

        public async Task InitializeAsync()
        {
            LoadSettings();
            if (!File.Exists(_filterFile))
                await UpdateListsAsync();
            await LoadFiltersAsync();
            AddDefaultYouTubeRules();
            AddGoogleAdsRules();
        }

        public async Task UpdateListsAsync()
        {
            using var http = new HttpClient();
            // EasyList
            var easy = await http.GetStringAsync("https://easylist.to/easylist/easylist.txt");
            var privacy = await http.GetStringAsync("https://easylist.to/easylist/easyprivacy.txt");
            var annoy = await http.GetStringAsync("https://ublockorigin.github.io/uAssets/filters/badware.txt");
            var all = easy + "\n" + privacy + "\n" + annoy;
            Directory.CreateDirectory(AppPaths.AppDataRoot);
            await File.WriteAllTextAsync(_filterFile, all);
            await LoadFiltersAsync();
            _lastUpdate = DateTime.UtcNow;
        }

        public bool ShouldBlock(string url, string documentUrl)
        {
            try
            {
                var u = new Uri(url);
                var host = u.Host;
                if (IsWhitelisted(host)) return false;
                // Allow core Google Search infrastructure to avoid breaking search UX
                var hostLower = host.ToLowerInvariant();
                bool isCoreGoogleHost = hostLower == "www.google.com" ||
                                        hostLower.EndsWith(".google.com") ||
                                        hostLower.EndsWith(".google.com.tr") ||
                                        hostLower.EndsWith("gstatic.com") ||
                                        hostLower.EndsWith("googleusercontent.com") ||
                                        hostLower == "consent.google.com" ||
                                        hostLower == "apis.google.com" ||
                                        hostLower == "ogs.google.com" ||
                                        hostLower == "fonts.googleapis.com" ||
                                        hostLower.EndsWith("fonts.gstatic.com");
                if (isCoreGoogleHost)
                {
                    var path = u.AbsolutePath.ToLowerInvariant();
                    if (!(path.StartsWith("/pagead/") || path.Contains("/adsid/") || hostLower.Contains("adservice")))
                    {
                        return false; // allow
                    }
                }
                // Host son ek eşleşmesi
                if (IsHostBlocked(host)) return true;
                // URL parçacığı eşleşmesi
                var full = u.AbsoluteUri;
                for (int i = 0; i < _urlContains.Count; i++)
                {
                    if (full.IndexOf(_urlContains[i], StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                return false;
            }
            catch { return false; }
        }

        public string BuildCosmeticCss(string documentUrl)
        {
            try
            {
                var host = new Uri(documentUrl).Host;
                var sb = new StringBuilder();
                // generic
                if (_cosmeticGeneric.Count > 0)
                {
                    sb.Append(string.Join(",", _cosmeticGeneric));
                    sb.Append("{display:none !important;}");
                }
                // domain specific (kökte ve alt alanlarda uygula)
                foreach (var kv in _cosmeticByDomain)
                {
                    if (host.EndsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        if (sb.Length > 0) sb.Append('\n');
                        sb.Append(string.Join(",", kv.Value));
                        sb.Append("{display:none !important;}");
                    }
                }
                return sb.ToString();
            }
            catch { return string.Empty; }
        }

        public string BuildSiteScript(string documentUrl)
        {
            try
            {
                var host = new Uri(documentUrl).Host;
                if (host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase))
                {
                    // Otomatik reklam atlama/skip ve sessize alma
                    return @"(function(){
  const trySkip=()=>{
    const btn=document.querySelector('.ytp-ad-skip-button, .ytp-ad-skip-button-modern');
    if(btn) btn.click();
    const player=document.querySelector('#movie_player');
    const video=document.querySelector('video');
    // Reklam sırasında sadece sessize al; agresif atlama yerine minimum müdahale
    if(player && player.classList.contains('ad-showing') && video){ try{ video.muted = true; }catch(e){} }
  };
  new MutationObserver(trySkip).observe(document.documentElement,{childList:true,subtree:true});
  setInterval(trySkip,800);
})();";
                }
            }
            catch {}
            return string.Empty;
        }

        public void EnableForHost(string host, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(host)) return;
            if (enabled)
                _whitelistHosts.Remove(NormalizeHost(host));
            else
                _whitelistHosts.Add(NormalizeHost(host));
            SaveSettings();
        }

        public bool IsWhitelisted(string host)
        {
            host = NormalizeHost(host);
            return _whitelistHosts.Any(w => host.EndsWith(w, StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeHost(string host)
        {
            return (host ?? string.Empty).Trim().Trim('.');
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFile))
                {
                    _settings = JsonSerializer.Deserialize<AdblockSettings>(File.ReadAllText(_settingsFile)) ?? new AdblockSettings();
                }
                _whitelistHosts.Clear();
                foreach (var h in _settings.Whitelist) _whitelistHosts.Add(NormalizeHost(h));
            }
            catch { _settings = new AdblockSettings(); }
        }

        private void SaveSettings()
        {
            try
            {
                _settings.Whitelist = _whitelistHosts.ToList();
                File.WriteAllText(_settingsFile, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        private async Task LoadFiltersAsync()
        {
            _blockedHosts.Clear();
            _urlContains.Clear();
            _cosmeticByDomain.Clear();
            _cosmeticGeneric.Clear();

            var lines = await File.ReadAllLinesAsync(_filterFile);
            foreach (var raw in lines)
            {
                var t = raw.Trim();
                if (string.IsNullOrEmpty(t) || t.StartsWith("#")) continue;
                // Cosmetic filters: domain##selector or ##selector
                if (t.Contains("##"))
                {
                    var idx = t.IndexOf("##", StringComparison.Ordinal);
                    var left = t.Substring(0, idx).Trim();
                    var sel = t.Substring(idx + 2).Trim();
                    if (string.IsNullOrWhiteSpace(sel)) continue;
                    if (string.IsNullOrWhiteSpace(left))
                    {
                        _cosmeticGeneric.Add(sel);
                    }
                    else
                    {
                        foreach (var d in left.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            var key = d.Trim();
                            if (!_cosmeticByDomain.TryGetValue(key, out var list))
                            {
                                list = new List<string>();
                                _cosmeticByDomain[key] = list;
                            }
                            list.Add(sel);
                        }
                    }
                    continue;
                }

                // ABP host rule: ||example.com^
                if (t.StartsWith("||"))
                {
                    var cut = t.Substring(2);
                    // Trim at options '$'
                    int dollar = cut.IndexOf('$');
                    if (dollar >= 0) cut = cut.Substring(0, dollar);
                    int end = cut.IndexOf('^');
                    if (end < 0) end = cut.IndexOf('/');
                    string host = end > 0 ? cut.Substring(0, end) : cut;
                    host = host.Trim('.').Trim();
                    // Validate domain candidate to avoid TLD-only like 'com'
                    if (IsValidDomainCandidate(host))
                    {
                        _blockedHosts.Add(host);
                    }
                    continue;
                }

                // Basit URL parça eşleşmesi: ads.js, /advertising/
                if (t.Length < 2 || t.Contains("$document")) continue;
                if (t.Contains(".js") || t.Contains("/ads") || t.Contains("advert"))
                {
                    _urlContains.Add(t.Trim('*'));
                }
            }
        }

        private bool IsHostBlocked(string host)
        {
            host = NormalizeHost(host);
            foreach (var blocked in _blockedHosts)
            {
                if (host.EndsWith(blocked, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsValidDomainCandidate(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) return false;
            // must look like domain.tld and not just TLD. Allow subdomains.
            if (!host.Contains('.')) return false;
            // simple strict pattern: labels of letters/digits/hyphen separated by dots, last label at least 2 chars
            if (!Regex.IsMatch(host, "^[A-Za-z0-9-]+(\\.[A-Za-z0-9-]+)+$")) return false;
            var lastDot = host.LastIndexOf('.');
            if (lastDot <= 0 || lastDot >= host.Length - 1) return false;
            var tld = host.Substring(lastDot + 1);
            if (tld.Length < 2) return false;
            // avoid accidentally adding bare TLDs
            var sld = host.Substring(0, lastDot);
            if (string.IsNullOrWhiteSpace(sld) || sld.Length < 2) return false;
            return true;
        }

        private void AddDefaultYouTubeRules()
        {
            // Network: doubleclick ve pagead alan adları
            _blockedHosts.Add("googleads.g.doubleclick.net");
            _blockedHosts.Add("doubleclick.net");
            _blockedHosts.Add("pagead2.googlesyndication.com");
            _blockedHosts.Add("pagead-googlehosted.l.google.com");

            // URL parçası: YouTube reklam API uçları ve izleme
            _urlContains.Add("/api/stats/ads");
            _urlContains.Add("/pagead/");
            _urlContains.Add("/ptracking");
            _urlContains.Add("/ads?");

            // Kozmetik: YouTube reklam blokları
            var ytSelectors = new List<string>
            {
                "#player-ads",
                ".video-ads",
                ".ytp-ad-module",
                ".ytd-promoted-sparkles-text-search-renderer",
                "ytd-action-companion-ad-renderer",
                "ytd-display-ad-renderer",
                "#masthead-ad",
                "ytd-rich-item-renderer:has(ytd-ad-slot-renderer)"
            };
            _cosmeticByDomain["youtube.com"] = ytSelectors;
        }

        private void AddGoogleAdsRules()
        {
            // Google Ads/AdSense/Publisher domains (suffix match)
            var hosts = new[]
            {
                "doubleclick.net",
                "googlesyndication.com",
                "googleadservices.com",
                "googletagservices.com",
                "googletagmanager.com",
                "gvt1.com",
                "gvt2.com"
            };
            foreach (var h in hosts) _blockedHosts.Add(h);

            // URL patterns commonly used by Google ads
            var urlParts = new[]
            {
                "/ads?",
                "/ad?",
                "/pagead/",
                "/googleads/",
                "/gpt.js",
                "//adservice.google.",
                "//securepubads.g.doubleclick.net/",
                "/adsid/integrator.js",
                "/adsid/integrator.sync.js",
                "/collect?v=2&tid=G-" // GA4 ping (isteğe bağlı, kullanıcı istediği için agresif)
            };
            _urlContains.AddRange(urlParts);
        }
    }
}



using System;
using System.IO;

namespace PifoSecureBrowser.Services
{
    public static class AppPaths
    {
        public static string AppDataRoot
        {
            get
            {
                var root = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Pifo Secure Browser(I guess)");
                Directory.CreateDirectory(root);
                return root;
            }
        }

        public static string BookmarksPath => Path.Combine(AppDataRoot, "bookmarks.json");
        public static string CachePath => Path.Combine(AppDataRoot, "cef_cache");
        public static string CookiesPath => Path.Combine(AppDataRoot, "cookies");
        public static string HistoryPath => Path.Combine(AppDataRoot, "history.json");
        public static string DownloadsDirectory
        {
            get
            {
                var path = Path.Combine(AppDataRoot, "downloads");
                Directory.CreateDirectory(path);
                return path;
            }
        }
    }
}



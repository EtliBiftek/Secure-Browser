using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PifoSecureBrowser.Models;

namespace PifoSecureBrowser.Services
{
    public class BookmarkService
    {
        public List<Bookmark> Bookmarks { get; private set; } = new();

        public void Load()
        {
            var path = AppPaths.BookmarksPath;
            if (!File.Exists(path))
            {
                Bookmarks = new List<Bookmark>();
                return;
            }
            var json = File.ReadAllText(path);
            var list = JsonSerializer.Deserialize<List<Bookmark>>(json);
            Bookmarks = list ?? new List<Bookmark>();
        }

        public void Save()
        {
            var json = JsonSerializer.Serialize(Bookmarks, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(AppPaths.BookmarksPath, json);
        }

        public void Add(string title, string url)
        {
            Bookmarks.Add(new Bookmark { Title = title, Url = url });
        }

        public void RemoveByUrl(string url)
        {
            Bookmarks.RemoveAll(b => b.Url == url);
        }
    }
}



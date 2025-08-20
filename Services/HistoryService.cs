using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using PifoSecureBrowser.Models;

namespace PifoSecureBrowser.Services
{
    public class HistoryService
    {
        private readonly object _lock = new();
        public List<HistoryEntry> Entries { get; private set; } = new();

        public void Load()
        {
            if (!File.Exists(AppPaths.HistoryPath)) { Entries = new(); return; }
            var json = File.ReadAllText(AppPaths.HistoryPath);
            Entries = JsonSerializer.Deserialize<List<HistoryEntry>>(json) ?? new();
        }

        public void Save()
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(Entries.OrderByDescending(e => e.VisitedAt), new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(AppPaths.HistoryPath, json);
            }
        }

        public void Add(string title, string url)
        {
            lock (_lock)
            {
                Entries.Add(new HistoryEntry { Title = title, Url = url, VisitedAt = DateTime.UtcNow });
            }
        }
    }
}



using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using PifoSecureBrowser.Models;

namespace PifoSecureBrowser.Services
{
    public class DownloadService
    {
        private readonly ConcurrentDictionary<int, DownloadItemInfo> _items = new();
        public IEnumerable<DownloadItemInfo> Items => _items.Values;

        public DownloadItemInfo StartOrUpdate(int id, string suggestedFileName, string url, long totalBytes)
        {
            var path = Path.Combine(AppPaths.DownloadsDirectory, suggestedFileName);
            var item = _items.GetOrAdd(id, _ => new DownloadItemInfo
            {
                Id = id,
                FileName = suggestedFileName,
                FullPath = path,
                Url = url,
                TotalBytes = totalBytes
            });
            item.TotalBytes = totalBytes;
            return item;
        }

        public void Progress(int id, long receivedBytes)
        {
            if (_items.TryGetValue(id, out var item))
            {
                item.ReceivedBytes = receivedBytes;
            }
        }

        public void Complete(int id)
        {
            if (_items.TryGetValue(id, out var item))
            {
                item.Completed = true;
                item.CompletedAt = System.DateTime.UtcNow;
            }
        }

        public void UpdatePath(int id, string fullPath)
        {
            if (_items.TryGetValue(id, out var item))
            {
                item.FullPath = fullPath;
            }
        }
    }
}



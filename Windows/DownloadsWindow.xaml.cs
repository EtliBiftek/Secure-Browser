using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using PifoSecureBrowser.Services;

namespace PifoSecureBrowser.Windows
{
    public partial class DownloadsWindow : Window
    {
        private static DownloadService? _serviceSingleton;
        private readonly DownloadService _downloads;
        public DownloadsWindow()
        {
            InitializeComponent();
            _downloads = _serviceSingleton ??= new DownloadService();
            CompositionTarget.Rendering += (_, __) => UpdateUi();
        }

        public static void AttachService(DownloadService service)
        {
            _serviceSingleton = service;
        }

        private Models.DownloadItemInfo? Current => _downloads.Items.OrderByDescending(i => i.Id).FirstOrDefault();

        private void UpdateUi()
        {
            var item = Current;
            if (item == null)
            {
                FileNameText.Text = "";
                StatsText.Text = "";
                Progress.Value = 0;
                return;
            }
            FileNameText.Text = item.FileName;
            double totalMb = item.TotalBytes > 0 ? item.TotalBytes / 1024d / 1024d : 0;
            double recvMb = item.ReceivedBytes > 0 ? item.ReceivedBytes / 1024d / 1024d : 0;
            // Basit hız tahmini
            double mbps = 0;
            if (!item.Completed && item.ReceivedBytes > 0)
            {
                var elapsed = (System.DateTime.UtcNow - item.StartedAt).TotalSeconds;
                if (elapsed > 0) mbps = (item.ReceivedBytes / 1024d / 1024d) / elapsed;
            }
            StatsText.Text = string.Format("{0:0.00} MB / {1:0.00} MB ({2:0.00} MB/sn)", recvMb, totalMb, mbps);
            if (item.TotalBytes > 0)
            {
                Progress.Value = (item.ReceivedBytes * 100.0) / item.TotalBytes;
            }
            else
            {
                Progress.IsIndeterminate = true;
            }

            if (item.Completed)
            {
                // Auto close on complete
                this.Close();
            }
        }

        private void OnRefreshClick(object sender, RoutedEventArgs e) => UpdateUi();
        private void OnOpenFolderClick(object sender, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(AppPaths.DownloadsDirectory) { UseShellExecute = true }); } catch { }
        }

        private void OnOpenItemClick(object sender, System.Windows.Input.MouseButtonEventArgs e) { }
    }
}



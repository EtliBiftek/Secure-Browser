using System.Diagnostics;
using System.Linq;
using System.Windows;
using PifoSecureBrowser.Services;

namespace PifoSecureBrowser.Windows
{
    public partial class HistoryWindow : Window
    {
        private readonly HistoryService _history = new();
        public HistoryWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            _history.Load();
            List.ItemsSource = _history.Entries.OrderByDescending(e => e.VisitedAt).ToList();
        }

        private void OnRefreshClick(object sender, RoutedEventArgs e) => LoadData();

        private void OnClearClick(object sender, RoutedEventArgs e)
        {
            _history.Entries.Clear();
            _history.Save();
            LoadData();
        }

        private void OnOpenClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (List.SelectedItem is Models.HistoryEntry entry && !string.IsNullOrWhiteSpace(entry.Url))
            {
                // Open inside our browser
                try
                {
                    if (this.Owner is MainWindow mw)
                    {
                        mw.OpenUrl(entry.Url, inNewTab: true);
                        this.Activate();
                    }
                }
                catch { }
            }
        }
    }
}



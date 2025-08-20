using System.Collections.Generic;
using System.Windows;

namespace PifoSecureBrowser.Windows
{
    public partial class ShortcutsWindow : Window
    {
        public ShortcutsWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            var items = new List<ShortcutItem>
            {
                new ShortcutItem("F1", "Github Sayfasını Aç"),
                new ShortcutItem("F5", "Sayfayı yenile"),
                new ShortcutItem("F12", "Kısayollar penceresini aç"),
                new ShortcutItem("Ctrl+H", "Geçmiş penceresini aç"),
                new ShortcutItem("Ctrl+I", "İndirilenler penceresini aç"),
                new ShortcutItem("Ctrl+E+X", "Eklentiler penceresini aç"),
                new ShortcutItem("Ctrl+Shift+W", "Aktif siteyi AdBlock beyaz listesine al/çıkar"),
                new ShortcutItem("Orta tık sekme", "Sekmeyi kapat"),
            };
            List.ItemsSource = items;
        }

        private record ShortcutItem(string Key, string Action);
    }
}



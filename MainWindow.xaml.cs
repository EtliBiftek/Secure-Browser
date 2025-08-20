using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PifoSecureBrowser.Controls;
// using PifoSecureBrowser.Services;
using System.Windows.Media;
using System.Linq;

namespace PifoSecureBrowser;

public partial class MainWindow : Window
{
    private const string HomeUrl = "https://www.google.com/";
    // private BookmarkService _bookmarkService;

    public MainWindow()
    {
        InitializeComponent();
        TrySetWindowIcon();

        CreateNewTab(HomeUrl);
        // Eğer ilk sekme Google yüklenmediyse, yüklendiğinde adresi ver
        var firstTab = CurrentTab();
        if (firstTab != null)
        {
            firstTab.Navigate(HomeUrl);
        }
        // Show startup toast after the first layout
        this.Loaded += (_, __) => ShowStartupToast();
    }

    private void TrySetWindowIcon()
    {
        try
        {
            var logoPathPng = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Logo.png");
            var logoPathIco = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Logo.ico");
            if (System.IO.File.Exists(logoPathIco))
            {
                Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPathIco));
            }
            else if (System.IO.File.Exists(logoPathPng))
            {
                Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPathPng));
            }
        }
        catch { }
    }

    private void CreateNewTab(string initialUrl)
    {
        var tabContent = new BrowserTab();
        tabContent.Navigate(initialUrl);
        tabContent.TitleChanged += (s, title) =>
        {
            if (Tabs.SelectedItem is TabItem selected && selected.Content == tabContent)
            {
                selected.Header = string.IsNullOrWhiteSpace(title) ? "New Tab" : title;
            }
        };
        tabContent.AddressChanged += (s, url) =>
        {
            if (Tabs.SelectedItem is TabItem selected && selected.Content == tabContent)
            {
                AddressBar.Text = url;
            }
        };

        var tab = new TabItem
        {
            Header = "Yeni Sekme",
            Content = tabContent
        };
        // Sekme başlığını metinle sınırlandırmak için min genişliği koru
        if (tab.MinWidth < 120) tab.MinWidth = 120;
        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;

        // Şablondaki kapatma butonunu bağla
        tab.ApplyTemplate();
        var closeButton = FindDescendantByName<Button>(tab, "CloseButton");
        if (closeButton != null)
        {
            closeButton.Click += (_, __) => CloseTab(tab);
        }

        // Orta tık ile kapatma
        tab.MouseDown += (s, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle && e.ButtonState == MouseButtonState.Pressed)
            {
                CloseTab(tab);
            }
        };
    }

    private BrowserTab? CurrentTab()
    {
        if (Tabs.SelectedItem is TabItem selected && selected.Content is BrowserTab btab)
        {
            return btab;
        }
        return null;
    }

    public void OpenUrl(string url, bool inNewTab = true)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (inNewTab)
        {
            CreateNewTab(url);
        }
        else
        {
            var tab = CurrentTab();
            if (tab == null) CreateNewTab(url); else tab.Navigate(url);
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => CurrentTab()?.GoBack();
    private void OnForwardClick(object sender, RoutedEventArgs e) => CurrentTab()?.GoForward();
    private void OnRefreshClick(object sender, RoutedEventArgs e) => CurrentTab()?.Reload();
    private void OnHomeClick(object sender, RoutedEventArgs e) => CurrentTab()?.Navigate(HomeUrl);

    // Git butonu kaldırıldı; Enter ile çalışır
    private void OnAddressBarKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            NavigateFromAddressBar();
        }
    }

    private void NavigateFromAddressBar()
    {
        var url = AddressBar.Text?.Trim();
        if (string.IsNullOrEmpty(url)) return;

        if (!url.Contains("://"))
        {
            if (url.Contains("."))
            {
                url = "https://" + url;
            }
            else
            {
                url = "https://www.google.com/search?q=" + Uri.EscapeDataString(url);
            }
        }
        CurrentTab()?.Navigate(url);
    }

    private void OnNewTabClick(object sender, RoutedEventArgs e) => CreateNewTab(HomeUrl);

    private void OnCloseTabClick(object sender, RoutedEventArgs e)
    {
        if (Tabs.SelectedItem is TabItem tab)
        {
            CloseTab(tab);
        }
    }

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Zen Tarayıcı\nCefSharp + WPF", "Hakkında", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // Yer imleri kaldırıldı

    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var tab = CurrentTab();
        if (tab != null)
        {
            AddressBar.Text = tab.CurrentAddress ?? "";
        }
    }

    private void CloseTab(TabItem tab)
    {
        var index = Tabs.Items.IndexOf(tab);
        if (index < 0) return;
        try
        {
            if (tab.Content is BrowserTab btab)
            {
                // Gracefully stop media/network and dispose Chromium instance
                try { btab.Dispose(); } catch { }
            }
        }
        catch { }
        Tabs.Items.RemoveAt(index);
        if (Tabs.Items.Count == 0)
        {
            CreateNewTab(HomeUrl);
        }
    }

    private static T? FindDescendantByName<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        if (parent == null) return null;
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T fe && fe.Name == name)
            {
                return fe;
            }
            var result = FindDescendantByName<T>(child, name);
            if (result != null) return result;
        }
        return null;
    }

    // Kısayollar: Ctrl+H (Geçmiş), Ctrl+I / Ctrl+I Dotless (İndirilenler)
    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (e.Key == Key.H)
            {
                e.Handled = true;
                ShowHistoryWindow();
            }
            else if (e.Key == Key.I)
            {
                e.Handled = true;
                ShowDownloadsWindow();
            }
            else if (e.Key == Key.E)
            {
                // Ctrl+E bekleme: sıradaki X ile aç/kapat
                _awaitingExtensionChord = true;
                e.Handled = true;
            }
            else if (_awaitingExtensionChord && e.Key == Key.X)
            {
                e.Handled = true;
                _awaitingExtensionChord = false;
                ShowExtensionsWindow();
            }
        }

        // F1: GitHub repo
        if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.F1)
        {
            e.Handled = true;
            OpenUrl("https://github.com/EtliBiftek/Secure-Browser", inNewTab: true);
        }
        // F5: Refresh current tab
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.F5)
        {
            e.Handled = true;
            var tab = CurrentTab();
            if (tab == null) return;
            // Güvenli yeniden yükleme; browser nesnesi kapalı ise sekmeyi yeniden oluştur
            if (!tab.TryReload())
            {
                var url = tab.CurrentAddress ?? HomeUrl;
                CloseTab(Tabs.SelectedItem as TabItem);
                CreateNewTab(string.IsNullOrWhiteSpace(url) ? HomeUrl : url);
            }
        }
        // F12: Shortcuts window
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.F12)
        {
            e.Handled = true;
            var w = new Windows.ShortcutsWindow { Owner = this };
            w.Show();
        }
    }

    private void ShowHistoryWindow()
    {
        var w = new Windows.HistoryWindow();
        w.Owner = this;
        w.Show();
    }

    private void ShowDownloadsWindow()
    {
        var w = new Windows.DownloadsWindow();
        w.Owner = this;
        w.Show();
    }

    private bool _awaitingExtensionChord = false;
    private void ShowExtensionsWindow()
    {
        var w = new Windows.ExtensionsWindow();
        w.Owner = this;
        w.Show();
    }

    private async void ShowStartupToast()
    {
        try
        {
            if (StartupToast == null) return;
            StartupToast.Opacity = 0.0;
            StartupToast.Visibility = Visibility.Visible;
            await FadeTo(StartupToast, 1.0, TimeSpan.FromMilliseconds(250));
            await Task.Delay(5000);
            await FadeTo(StartupToast, 0.0, TimeSpan.FromMilliseconds(400));
            StartupToast.Visibility = Visibility.Collapsed;
        }
        catch { }
    }

    private static async Task FadeTo(UIElement element, double targetOpacity, TimeSpan duration)
    {
        double start = element.Opacity;
        double delta = targetOpacity - start;
        const int fps = 60;
        int steps = Math.Max(1, (int)(duration.TotalSeconds * fps));
        for (int i = 1; i <= steps; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(duration.TotalSeconds / steps));
            element.Opacity = start + delta * i / steps;
        }
        element.Opacity = targetOpacity;
    }

    // Özel başlık çubuğu: sürükle, minimize/maksimize/çıkış
    private void OnDragWindow(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Ensure all tabs are disposed so that audio/video stops
        try
        {
            foreach (var item in Tabs.Items.Cast<TabItem>().ToList())
            {
                if (item.Content is BrowserTab btab)
                {
                    try { btab.Dispose(); } catch { }
                }
            }
        }
        catch { }
        try
        {
            // Tüm pencereler kapanmadan önce CEF çerez temizliği (ek güvence)
            var cm = CefSharp.Cef.GetGlobalCookieManager();
            try { cm.DeleteCookies("", ""); } catch { }
        }
        catch { }
        base.OnClosing(e);
    }
}
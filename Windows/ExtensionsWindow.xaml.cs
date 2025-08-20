using System.Windows;
using PifoSecureBrowser.Services;

namespace PifoSecureBrowser.Windows
{
    public partial class ExtensionsWindow : Window
    {
        public ExtensionsWindow()
        {
            InitializeComponent();
            AdBlockCheck.IsChecked = ExtensionsService.Instance.IsAdBlockEnabled;
        }

        private void OnToggleAdBlock(object sender, RoutedEventArgs e)
        {
            ExtensionsService.Instance.EnableAdBlock(AdBlockCheck.IsChecked == true);
        }

        private void OnRemoveAdBlock(object sender, RoutedEventArgs e)
        {
            ExtensionsService.Instance.RemoveAdBlock();
            AdBlockCheck.IsChecked = false;
        }
    }
}



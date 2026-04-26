using System.Windows;
using System.Windows.Controls;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class SettingsPage : UserControl
    {
        private readonly IAppConfigProvider? _appConfigProvider;

        public SettingsPage()
        {
            InitializeComponent();
        }

        public SettingsPage(IAppConfigProvider appConfigProvider) : this()
        {
            _appConfigProvider = appConfigProvider;
        }

        private void CleanupDriverButton_Click(object sender, RoutedEventArgs e)
        {
            DriverUninstallHelper.UninstallPawnIO(_appConfigProvider);
        }
    }
}

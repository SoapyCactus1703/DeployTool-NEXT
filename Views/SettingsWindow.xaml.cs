using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Controls;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsViewModel _viewModel;
        private readonly IAppConfigProvider _appConfigProvider;

        public SettingsWindow(ISettingsService settingsService, ILogService logService, IAppConfigProvider appConfigProvider)
        {
            InitializeComponent();
            _appConfigProvider = appConfigProvider;
            _viewModel = new SettingsViewModel(settingsService, logService);
            DataContext = _viewModel;

            Loaded += (_, _) =>
            {
                if (_viewModel.LogEntries.Count > 0)
                    LogListBox.ScrollIntoView(_viewModel.LogEntries[_viewModel.LogEntries.Count - 1]);
            };

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _viewModel.Dispose();
            base.OnClosed(e);
        }

        private void CleanupDriverButton_Click(object sender, RoutedEventArgs e)
        {
            DriverUninstallHelper.UninstallPawnIO(_appConfigProvider);
        }
    }
}

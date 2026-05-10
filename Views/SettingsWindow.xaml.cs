using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Controls;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsViewModel _viewModel;
        private readonly IAppConfigProvider _appConfigProvider;

        public SettingsWindow(SettingsViewModel viewModel, IAppConfigProvider appConfigProvider)
        {
            InitializeComponent();
            _appConfigProvider = appConfigProvider;
            _viewModel = viewModel;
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

        protected override void OnClosed(System.EventArgs e)
        {
            _viewModel.Dispose();
            base.OnClosed(e);
        }

        private void CleanupDriverButton_Click(object sender, RoutedEventArgs e)
        {
            var confirm = CustomDialogWindow.ShowConfirm(
                "确定要卸载 PawnIO 驱动吗？\n\n卸载后硬件监控功能将无法使用，直到重新安装驱动。",
                "卸载驱动");

            if (!confirm) return;

            var result = DriverUninstallHelper.UninstallPawnIO(_appConfigProvider);

            switch (result.Status)
            {
                case DriverUninstallStatus.Success:
                    CustomDialogWindow.ShowInfo("驱动卸载程序已启动，请按照提示完成卸载。", "卸载驱动");
                    break;
                case DriverUninstallStatus.NotFound:
                    CustomDialogWindow.ShowWarning("未找到 PawnIO 驱动卸载程序，可能驱动未安装或已被卸载。", "卸载驱动");
                    break;
                case DriverUninstallStatus.Failed:
                    CustomDialogWindow.ShowError($"卸载驱动失败: {result.ErrorMessage}", "错误");
                    break;
            }
        }
    }
}

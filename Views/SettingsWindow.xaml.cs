using System.Diagnostics;
using System.IO;
using System.Windows;
using SmartDeployTool.Controls;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsViewModel _viewModel;

        public SettingsWindow(ISettingsService settingsService, ILogService logService)
        {
            InitializeComponent();
            _viewModel = new SettingsViewModel(settingsService, logService);
            DataContext = _viewModel;

            Loaded += (_, _) =>
            {
                if (_viewModel.LogEntries.Count > 0)
                    LogListBox.ScrollIntoView(_viewModel.LogEntries[_viewModel.LogEntries.Count - 1]);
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

        private void CleanupDriverButton_Click(object sender, RoutedEventArgs e)
        {
            var confirm = CustomDialogWindow.ShowConfirm(
                "确定要卸载 PawnIO 驱动吗？\n\n卸载后硬件监控功能将无法使用，直到重新安装驱动。",
                "卸载驱动");

            if (confirm)
            {
                try
                {
                    var uninstallPath = @"C:\Program Files\PawnIO\uninstall.exe";
                    if (File.Exists(uninstallPath))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = uninstallPath,
                            Arguments = "-uninstall -silent",
                            UseShellExecute = true,
                            Verb = "runas"
                        };
                        using (Process.Start(psi)) { }
                        CustomDialogWindow.ShowInfo("驱动卸载程序已启动，请按照提示完成卸载。", "卸载驱动");
                    }
                    else
                    {
                        CustomDialogWindow.ShowWarning("未找到 PawnIO 驱动卸载程序，可能驱动未安装或已被卸载。", "卸载驱动");
                    }
                }
                catch (System.Exception ex)
                {
                    CustomDialogWindow.ShowError($"卸载驱动失败: {ex.Message}", "错误");
                }
            }
        }
    }
}

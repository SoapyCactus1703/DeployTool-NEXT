using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using SmartDeployTool.Controls;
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

    internal static class DriverUninstallHelper
    {
        internal static void UninstallPawnIO(IAppConfigProvider? appConfigProvider)
        {
            var confirm = CustomDialogWindow.ShowConfirm(
                "确定要卸载 PawnIO 驱动吗？\n\n卸载后硬件监控功能将无法使用，直到重新安装驱动。",
                "卸载驱动");

            if (!confirm) return;

            try
            {
                var uninstallPaths = appConfigProvider?.PawnIOUninstallPaths ??
                    new List<string> { @"C:\Program Files\PawnIO\uninstall.exe", @"C:\Program Files (x86)\PawnIO\uninstall.exe" };

                string? foundPath = null;
                foreach (var path in uninstallPaths)
                {
                    if (File.Exists(path))
                    {
                        foundPath = path;
                        break;
                    }
                }

                if (foundPath != null)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = foundPath,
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

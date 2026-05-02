using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public class WpsActivationService : IWpsActivationService
    {
        [DllImport("shell32.dll")]
        private static extern IntPtr ShellExecute(IntPtr hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        public void SwitchToEnglishInputMethod()
        {
            InputMethodManager.SetEnglishInputMethod();
        }

        public void ShowVirtualKeyboard()
        {
            try
            {
                ShellExecute(IntPtr.Zero, "open", "tabtip.exe", "", "", 1);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"虚拟键盘启动失败: {ex.Message}");
            }
        }

        public bool IsTouchDevice()
        {
            return TouchDetectionService.IsTouchDevice();
        }

        public void OpenActivationUrl(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"打开URL失败: {ex.Message}");
            }
        }
    }
}

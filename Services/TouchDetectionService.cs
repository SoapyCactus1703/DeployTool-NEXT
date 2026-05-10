using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public static class TouchDetectionService
    {
        private const int SM_DIGITIZER = 94;
        private const int NID_READY = 0x80;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        public static bool IsTouchDevice()
        {
            try
            {
                int digitizer = GetSystemMetrics(SM_DIGITIZER);
                return (digitizer & NID_READY) != 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"触摸设备检测失败: {ex.Message}");
                return false;
            }
        }
    }
}

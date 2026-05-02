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
        private const int NID_MULTI_INPUT = 0x40;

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

        public static int GetTouchInputCount()
        {
            try
            {
                int digitizer = GetSystemMetrics(SM_DIGITIZER);
                return (digitizer & NID_MULTI_INPUT) != 0 ? digitizer & 0xFF : 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取触摸输入数量失败: {ex.Message}");
                return 0;
            }
        }
    }
}

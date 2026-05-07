using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SmartDeployTool.Helpers
{
    [SupportedOSPlatform("windows")]
    public static class InputMethodManager
    {
        [DllImport("imm32.dll")]
        private static extern IntPtr ImmGetContext(IntPtr hWnd);

        [DllImport("imm32.dll")]
        private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);

        [DllImport("imm32.dll")]
        private static extern bool ImmSetConversionStatus(IntPtr hIMC, int fdwConversion, int fdwSentence);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        private const int IME_CMODE_ALPHANUMERIC = 0x0000;
        private const int IME_CMODE_NATIVE = 0x0001;

        public static void SetEnglishInputMethod()
        {
            SetInputMode(IME_CMODE_ALPHANUMERIC);
        }

        public static void SetChineseInputMethod()
        {
            SetInputMode(IME_CMODE_NATIVE);
        }

        private static void SetInputMode(int conversionMode)
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow();
                IntPtr hIMC = ImmGetContext(hWnd);

                try
                {
                    if (hIMC != IntPtr.Zero)
                    {
                        ImmSetConversionStatus(hIMC, conversionMode, 0);
                    }
                }
                finally
                {
                    if (hIMC != IntPtr.Zero)
                        ImmReleaseContext(hWnd, hIMC);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"输入法切换失败: {ex.Message}");
            }
        }
    }
}

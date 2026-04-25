using System;
using System.Runtime.InteropServices;

namespace SmartDeployTool.Helpers
{
    /// <summary>
    /// 输入法管理器 - 用于切换输入法
    /// </summary>
    public static class InputMethodManager
    {
        [DllImport("imm32.dll")]
        private static extern IntPtr ImmGetContext(IntPtr hWnd);

        [DllImport("imm32.dll")]
        private static extern bool ImmSetConversionStatus(IntPtr hIMC, int fdwConversion, int fdwSentence);

        [DllImport("imm32.dll")]
        private static extern bool ImmGetConversionStatus(IntPtr hIMC, out int lpdwConversion, out int lpdwSentence);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        private const int IME_CMODE_ALPHANUMERIC = 0x0000;
        private const int IME_CMODE_NATIVE = 0x0001;
        private const int IME_CMODE_KATAKANA = 0x0002;
        private const int IME_CMODE_LANGUAGE = 0x0003;
        private const int IME_CMODE_FULLSHAPE = 0x0008;
        private const int IME_CMODE_ROMAN = 0x0010;
        private const int IME_CMODE_CHARCODE = 0x0020;
        private const int IME_CMODE_HANJACONVERT = 0x0040;
        private const int IME_CMODE_SOFTKBD = 0x0080;
        private const int IME_CMODE_NOCONVERSION = 0x0100;
        private const int IME_CMODE_EUDC = 0x0200;
        private const int IME_CMODE_SYMBOL = 0x0400;
        private const int IME_CMODE_FIXED = 0x0800;

        /// <summary>
        /// 切换到英文输入模式
        /// </summary>
        public static void SetEnglishInputMethod()
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow();
                IntPtr hIMC = ImmGetContext(hWnd);

                if (hIMC != IntPtr.Zero)
                {
                    ImmSetConversionStatus(hIMC, IME_CMODE_ALPHANUMERIC, 0);
                }
            }
            catch
            {
                // 忽略错误
            }
        }

        /// <summary>
        /// 切换到中文输入模式
        /// </summary>
        public static void SetChineseInputMethod()
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow();
                IntPtr hIMC = ImmGetContext(hWnd);

                if (hIMC != IntPtr.Zero)
                {
                    ImmSetConversionStatus(hIMC, IME_CMODE_NATIVE, 0);
                }
            }
            catch
            {
                // 忽略错误
            }
        }
    }
}

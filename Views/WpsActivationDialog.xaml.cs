using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using SmartDeployTool.Controls;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class WpsActivationDialog : Window
    {
        private readonly string _encryptedKey;
        private bool _isPasswordVerified = false;
        private bool _isCopying = false;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("shell32.dll")]
        private static extern IntPtr ShellExecute(IntPtr hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        public WpsActivationDialog(string encryptedKey)
        {
            InitializeComponent();
            _encryptedKey = encryptedKey;
            
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                    Close();
                }
                else if (e.Key == Key.Enter && !_isPasswordVerified)
                {
                    OkButton_Click(s, e);
                }
            };
            
            passwordBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && !_isPasswordVerified)
                {
                    OkButton_Click(s, e);
                }
            };
            
            passwordBox.GotFocus += PasswordBox_GotFocus;

            Loaded += (s, e) =>
            {
                if (TouchDetectionService.IsTouchDevice())
                {
                    passwordBox.Focus();
                }
            };
        }

        private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                InputMethodManager.SetEnglishInputMethod();
            }
            catch
            {
            }

            if (TouchDetectionService.IsTouchDevice())
            {
                try
                {
                    ShellExecute(IntPtr.Zero, "open", "tabtip.exe", "", "", 1);
                }
                catch
                {
                }
            }
        }

        /// <summary>
        /// 标题栏拖动
        /// </summary>
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        /// <summary>
        /// 确定按钮 - 验证密码并解密
        /// </summary>
        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            var password = passwordBox.Password;

            if (string.IsNullOrEmpty(password))
            {
                ShowError("请输入密码");
                return;
            }

            // 密码正确，解密激活码（使用 PBKDF2 派生密钥）
            try
            {
                var activationKey = AesEncryption.Decrypt(_encryptedKey, password);
                
                // 显示激活码界面
                ShowActivationKey(activationKey);
            }
            catch (Exception ex)
            {
                ShowError($"密码错误或解密失败：{ex.Message}");
                passwordBox.Clear();
                passwordBox.Focus();
            }
        }

        /// <summary>
        /// 取消按钮
        /// </summary>
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// 关闭按钮
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        /// <summary>
        /// 复制按钮 - 复制激活码到剪贴板并关闭对话框
        /// </summary>
        private async void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isCopying) return;
            _isCopying = true;

            try
            {
                var button = (Button)sender;
                button.IsEnabled = false;

                Clipboard.SetText(activationKeyText.Text);

                var originalContent = button.Content;
                button.Content = "✓ 已复制";
                button.Background = new SolidColorBrush(Color.FromRgb(76, 175, 80));

                await Task.Delay(500);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _isCopying = false;
                CustomDialogWindow.ShowError($"复制失败：{ex.Message}", "错误");
            }
        }

        /// <summary>
        /// 显示错误信息
        /// </summary>
        private void ShowError(string message)
        {
            errorText.Text = message;
            errorText.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// 显示激活码界面
        /// </summary>
        private void ShowActivationKey(string activationKey)
        {
            _isPasswordVerified = true;
            
            // 切换界面
            PasswordPanel.Visibility = Visibility.Collapsed;
            ActivationKeyPanel.Visibility = Visibility.Visible;
            ButtonPanel.Visibility = Visibility.Collapsed;
            
            // 设置激活码（分段显示，更易读）
            activationKeyText.Text = activationKey;
            
            Title = "✓ WPS 激活码";
        }
    }
}

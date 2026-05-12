using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Controls
{
    public enum CustomDialogResult
    {
        None,
        OK,
        Cancel,
        Yes,
        No
    }

    public enum CustomDialogIcon
    {
        Info,
        Warning,
        Error,
        Question
    }

    public partial class CustomDialogWindow : Window
    {
        public CustomDialogResult CustomResult { get; private set; } = CustomDialogResult.None;

        private string? _detailContent;

        public CustomDialogWindow(string message, string title, CustomDialogIcon icon, bool showCancel = false, bool showYesNo = false, string? detail = null)
        {
            InitializeComponent();
            Title = title;
            MessageText.Text = message;
            IconText.Text = GetIconText(icon);
            IconText.Foreground = GetIconColor(icon);
            IconBorder.Background = GetIconBackground(icon);

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    CustomResult = CustomDialogResult.Cancel;
                    Close();
                }
            };

            Closing += (s, e) =>
            {
                base.DialogResult = CustomResult == CustomDialogResult.OK
                    || CustomResult == CustomDialogResult.Yes;
            };

            if (!string.IsNullOrEmpty(detail))
            {
                _detailContent = detail;
                DetailText.Text = detail;
                DetailPanel.Visibility = Visibility.Visible;
            }

            if (showYesNo)
            {
                OkButton.Visibility = Visibility.Collapsed;
                YesButton.Visibility = Visibility.Visible;
                NoButton.Visibility = Visibility.Visible;
            }
            else if (showCancel)
            {
                OkButton.Content = "确定";
                CancelButton.Visibility = Visibility.Visible;
            }
            else
            {
                OkButton.Content = "确定";
            }
        }

        private string GetIconText(CustomDialogIcon icon)
        {
            return icon switch
            {
                CustomDialogIcon.Info => "i",
                CustomDialogIcon.Warning => "!",
                CustomDialogIcon.Error => "✕",
                CustomDialogIcon.Question => "?",
                _ => "i"
            };
        }

        private System.Windows.Media.Brush GetIconColor(CustomDialogIcon icon)
        {
            var fallback = icon switch
            {
                CustomDialogIcon.Warning => System.Windows.Media.Brushes.Orange,
                CustomDialogIcon.Error => System.Windows.Media.Brushes.Red,
                _ => System.Windows.Media.Brushes.DodgerBlue
            };

            var key = icon switch
            {
                CustomDialogIcon.Warning => "WarningBrush",
                CustomDialogIcon.Error => "ErrorBrush",
                _ => "AccentBrush"
            };

            return Application.Current?.TryFindResource(key) as System.Windows.Media.Brush ?? fallback;
        }

        private System.Windows.Media.Brush GetIconBackground(CustomDialogIcon icon)
        {
            var fallback = icon switch
            {
                CustomDialogIcon.Warning => System.Windows.Media.Brushes.LightYellow,
                CustomDialogIcon.Error => System.Windows.Media.Brushes.MistyRose,
                _ => System.Windows.Media.Brushes.LightGray
            };

            var key = icon switch
            {
                CustomDialogIcon.Warning => "IconBackgroundOrangeBrush",
                CustomDialogIcon.Error => "DangerBackgroundBrush",
                _ => "HoverBackgroundBrush"
            };

            return Application.Current?.TryFindResource(key) as System.Windows.Media.Brush ?? fallback;
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_detailContent))
            {
                Clipboard.SetText(_detailContent);
                CopyButton.Content = "已复制";
                CopyButton.IsEnabled = false;
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            CustomResult = CustomDialogResult.OK;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            CustomResult = CustomDialogResult.Cancel;
            Close();
        }

        private void YesButton_Click(object sender, RoutedEventArgs e)
        {
            CustomResult = CustomDialogResult.Yes;
            Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            CustomResult = CustomDialogResult.No;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            CustomResult = CustomDialogResult.Cancel;
            Close();
        }

        public static CustomDialogResult Show(string message, string title = "提示", CustomDialogIcon icon = CustomDialogIcon.Info, bool showCancel = false, bool showYesNo = false, string? detail = null)
        {
            var mainWindow = Application.Current?.MainWindow;
            var mainVm = mainWindow?.DataContext as MainViewModel;
            if (mainVm != null)
                mainVm.PushDialog();

            try
            {
                var dialog = new CustomDialogWindow(message, title, icon, showCancel, showYesNo, detail);
                if (mainWindow != null && mainWindow.IsLoaded && mainWindow != dialog)
                {
                    dialog.Owner = mainWindow;
                }
                dialog.ShowDialog();
                return dialog.CustomResult;
            }
            finally
            {
                if (mainVm != null)
                    mainVm.PopDialog();
            }
        }

        public static bool ShowConfirm(string message, string title = "确认")
        {
            var result = Show(message, title, CustomDialogIcon.Question, showYesNo: true);
            return result == CustomDialogResult.Yes;
        }

        public static void ShowInfo(string message, string title = "提示")
        {
            Show(message, title, CustomDialogIcon.Info);
        }

        public static void ShowWarning(string message, string title = "警告")
        {
            Show(message, title, CustomDialogIcon.Warning);
        }

        public static void ShowError(string message, string title = "错误", string? detail = null)
        {
            Show(message, title, CustomDialogIcon.Error, detail: detail);
        }
    }
}

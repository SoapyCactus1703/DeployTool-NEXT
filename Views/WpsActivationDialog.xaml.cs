using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using SmartDeployTool.Controls;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class WpsActivationDialog : Window
    {
        private readonly WpsActivationViewModel _viewModel;
        private bool _isCopying;

        public WpsActivationDialog(WpsActivationViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;

            _viewModel.CloseRequested += (dialogResult) =>
            {
                DialogResult = dialogResult;
                Close();
            };

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    _viewModel.RequestClose(false);
                }
                else if (e.Key == Key.Enter && !_viewModel.IsPasswordVerified)
                {
                    OkButton_Click(s, e);
                }
            };

            passwordBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && !_viewModel.IsPasswordVerified)
                {
                    OkButton_Click(s, e);
                }
            };

            passwordBox.GotFocus += PasswordBox_GotFocus;

            Loaded += (s, e) =>
            {
                if (_viewModel.IsPasswordPanelVisible && TouchDetectionService.IsTouchDevice())
                {
                    passwordBox.Focus();
                }
            };
        }

        private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            _viewModel.OnPasswordBoxGotFocus();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_viewModel.VerifyPassword(passwordBox.Password))
            {
                passwordBox.Clear();
                passwordBox.Focus();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.RequestClose(false);
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _viewModel.Dispose();
            base.OnClosed(e);
        }

        private async void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isCopying) return;
            _isCopying = true;

            try
            {
                var button = (Button)sender;
                button.IsEnabled = false;

                Clipboard.SetText(_viewModel.ActivationKey);

                button.Content = "✓ 已复制";
                button.Background = (Brush)FindResource("SuccessBrush");

                await Task.Delay(500);
                _viewModel.RequestClose(true);
            }
            catch (Exception ex)
            {
                _isCopying = false;
                CustomDialogWindow.ShowError($"复制失败：{ex.Message}", "错误");
            }
        }
    }
}

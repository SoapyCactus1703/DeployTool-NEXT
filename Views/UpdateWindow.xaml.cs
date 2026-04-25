using System;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Controls;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class UpdateWindow : Window
    {
        private readonly UpdateViewModel _viewModel;

        public UpdateWindow(UpdateViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            Loaded += UpdateWindow_Loaded;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    _viewModel.CancelDownload();
                    Close();
                }
            };
        }

        private async void UpdateWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await _viewModel.CheckUpdateAsync();
            }
            catch (Exception ex)
            {
                CustomDialogWindow.ShowError($"检查更新失败: {ex.Message}", "错误");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.CancelDownload();
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _viewModel.Dispose();
            base.OnClosed(e);
        }
    }
}

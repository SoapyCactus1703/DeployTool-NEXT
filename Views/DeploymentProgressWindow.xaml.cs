using System.Windows;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class DeploymentProgressWindow : Window
    {
        public DeploymentProgressViewModel ViewModel { get; }

        public DeploymentProgressWindow(DeploymentProgressViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;

            TitleText.Text = $"部署进度 - {ViewModel.PlanName}";
            LogItemsControl.ItemsSource = ViewModel.Logs;

            ViewModel.PropertyChanged += ViewModel_PropertyChanged;

            Loaded += DeploymentProgressWindow_Loaded;
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(ViewModel.IsCancelButtonVisible):
                    CancelButton.Visibility = ViewModel.IsCancelButtonVisible
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                    break;
                case nameof(ViewModel.IsConfirmButtonVisible):
                    ConfirmButton.Visibility = ViewModel.IsConfirmButtonVisible
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                    break;
                case nameof(ViewModel.CancelButtonText):
                    CancelButton.Content = ViewModel.CancelButtonText;
                    break;
            }
        }

        private async void DeploymentProgressWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ViewModel.ExecuteDeploymentAsync();
            }
            catch (System.Exception ex)
            {
                ViewModel.AddLog($"部署出错: {ex.Message}");
                ViewModel.AddLog("部署已终止，请检查错误信息后重试");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.CancelCommand.Execute(null);
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            ViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}

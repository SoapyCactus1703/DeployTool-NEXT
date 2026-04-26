using System.Windows;
using System.Windows.Input;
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

            ViewModel.PropertyChanged += ViewModel_PropertyChanged;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    if (ViewModel.IsCancelButtonVisible)
                        ViewModel.CancelCommand.Execute(null);
                }
            };

            Loaded += DeploymentProgressWindow_Loaded;
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DeploymentProgressViewModel.IsCompleted))
            {
                if (ViewModel.IsCompleted)
                {
                    Activate();
                }
            }
        }

        private void DeploymentProgressWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _ = ViewModel.ExecuteDeploymentAsync();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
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

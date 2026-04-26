using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class CustomDeploymentDialog : Window
    {
        public CustomDeploymentViewModel ViewModel { get; }

        public CustomDeploymentDialog(CustomDeploymentViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) DialogResult = false;
            };
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void ExecuteButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.ExecuteCommand.Execute(null);
            if (ViewModel.DeploymentExecuted)
            {
                DialogResult = true;
            }
        }

        protected override void OnClosed(System.EventArgs e)
        {
            ViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}

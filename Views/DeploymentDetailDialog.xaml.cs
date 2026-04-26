using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class DeploymentDetailDialog : Window
    {
        public DeploymentDetailDialog(DeploymentDetailViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class DeploymentPage : UserControl
    {
        public DeploymentPage()
        {
            InitializeComponent();
        }

        private void FlowItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is DeploymentPlanInfo plan)
            {
                var viewModel = DataContext as ViewModels.DeploymentViewModel;
                viewModel?.OpenFlowDialogCommand.Execute(plan);
            }
        }

        private void SingleItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is SingleItemConfig item)
            {
                var viewModel = DataContext as ViewModels.DeploymentViewModel;
                viewModel?.OpenSingleDialogCommand.Execute(item);
            }
        }

        private void CustomDeployment_Click(object sender, MouseButtonEventArgs e)
        {
            var viewModel = DataContext as ViewModels.DeploymentViewModel;
            viewModel?.OpenCustomDeploymentCommand.Execute(null);
        }

        private void ConnectionStatus_Click(object sender, MouseButtonEventArgs e)
        {
            var viewModel = DataContext as ViewModels.DeploymentViewModel;
            viewModel?.RefreshConnectionCommand.Execute(null);
        }
    }
}

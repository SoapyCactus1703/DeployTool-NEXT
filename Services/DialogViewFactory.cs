using SmartDeployTool.ViewModels;
using SmartDeployTool.Views;

namespace SmartDeployTool.Services
{
    public class DialogViewFactory : IDialogViewFactory
    {
        public object CreateFlowDeploymentDialog(FlowDeploymentViewModel viewModel)
        {
            return new FlowDeploymentDialog(viewModel);
        }

        public object CreateWpsActivationDialog(WpsActivationViewModel viewModel)
        {
            return new WpsActivationDialog(viewModel);
        }

        public object CreateSingleItemDialog(SingleItemViewModel viewModel)
        {
            return new SingleItemDialog(viewModel);
        }

        public object CreateCustomDeploymentDialog(CustomDeploymentViewModel viewModel)
        {
            return new CustomDeploymentDialog(viewModel);
        }

        public object CreateDeploymentProgressWindow(DeploymentProgressViewModel viewModel)
        {
            return new DeploymentProgressWindow(viewModel);
        }

        public object CreateSettingsWindow(SettingsViewModel viewModel, IAppConfigProvider appConfigProvider)
        {
            return new SettingsWindow(viewModel, appConfigProvider);
        }

        public object CreateUpdateWindow(UpdateViewModel viewModel)
        {
            return new UpdateWindow(viewModel);
        }

        public object CreateDeploymentDetailDialog(DeploymentDetailViewModel viewModel)
        {
            return new DeploymentDetailDialog(viewModel);
        }

        public object CreateSystemDetailWindow()
        {
            return new SystemDetailWindow();
        }
    }
}

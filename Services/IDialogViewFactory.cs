using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Services
{
    public interface IDialogViewFactory
    {
        object CreateFlowDeploymentDialog(FlowDeploymentViewModel viewModel);
        object CreateWpsActivationDialog(WpsActivationViewModel viewModel);
        object CreateSingleItemDialog(SingleItemViewModel viewModel);
        object CreateCustomDeploymentDialog(CustomDeploymentViewModel viewModel);
        object CreateDeploymentProgressWindow(DeploymentProgressViewModel viewModel);
        object CreateSettingsWindow(SettingsViewModel viewModel, IAppConfigProvider appConfigProvider);
        object CreateUpdateWindow(UpdateViewModel viewModel);
        object CreateDeploymentDetailDialog(DeploymentDetailViewModel viewModel);
        object CreateSystemDetailWindow();
    }
}

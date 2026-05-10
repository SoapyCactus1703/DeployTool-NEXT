using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Services
{
    public interface IDialogService
    {
        void ShowFlowDeploymentDialog(DeploymentPlan plan);
        void ShowSingleItemDialog(SingleItemConfig item);
        void ShowCustomDeploymentDialog();
        void ShowDeploymentProgress(DeploymentPlan plan, Dictionary<string, string> userSelections);
        void ShowSettingsWindow();
        void ShowUpdateWindow();
        void ShowDeploymentDetailDialog(string planName, List<SoftwareDisplayItem> items);
        void ShowSystemDetailWindow();
        void CloseSystemDetailWindow();
        bool ShowConfirm(string message, string title);
        void ShowInfo(string message, string title);
        void ShowWarning(string message, string title);
        void ShowError(string message, string title);
    }

    public class DialogService : IDialogService
    {
        private readonly IServiceProvider _serviceProvider;
        private Views.SystemDetailWindow? _systemDetailWindow;

        private System.Windows.Window? GetMainWindow() => System.Windows.Application.Current?.MainWindow;

        public DialogService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void ShowFlowDeploymentDialog(DeploymentPlan plan)
        {
            var viewModel = ActivatorUtilities.CreateInstance<FlowDeploymentViewModel>(_serviceProvider, plan);
            var dialog = new Views.FlowDeploymentDialog(viewModel);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowSingleItemDialog(SingleItemConfig item)
        {
            if (item.Id == AppConstants.SpecialItems.WpsActivationId)
            {
                var appConfigProvider = _serviceProvider.GetRequiredService<IAppConfigProvider>();
                appConfigProvider.Reload();
                var encryptedKeyBytes = appConfigProvider.GetEncryptedActivationKeyBytes();
                
                if (encryptedKeyBytes.Length == 0)
                {
                    ShowError("未配置 WPS 激活码", "错误");
                    return;
                }

                var viewModel = ActivatorUtilities.CreateInstance<WpsActivationViewModel>(_serviceProvider, encryptedKeyBytes);
                var dialog = new Views.WpsActivationDialog(viewModel)
                {
                    Owner = GetMainWindow()
                };
                dialog.ShowDialog();
                
                Array.Clear(encryptedKeyBytes, 0, encryptedKeyBytes.Length);
                return;
            }

            var singleItemViewModel = ActivatorUtilities.CreateInstance<SingleItemViewModel>(_serviceProvider, item);
            var normalDialog = new Views.SingleItemDialog(singleItemViewModel)
            {
                Owner = GetMainWindow()
            };
            normalDialog.ShowDialog();
        }

        public void ShowCustomDeploymentDialog()
        {
            var viewModel = _serviceProvider.GetRequiredService<CustomDeploymentViewModel>();
            var dialog = new Views.CustomDeploymentDialog(viewModel);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowDeploymentProgress(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            var viewModel = ActivatorUtilities.CreateInstance<DeploymentProgressViewModel>(_serviceProvider, plan, userSelections);
            var progressWindow = new Views.DeploymentProgressWindow(viewModel);
            progressWindow.Owner = GetMainWindow();
            progressWindow.ShowDialog();
        }

        public void ShowSettingsWindow()
        {
            var viewModel = _serviceProvider.GetRequiredService<SettingsViewModel>();
            var appConfigProvider = _serviceProvider.GetRequiredService<IAppConfigProvider>();
            var settingsWindow = new Views.SettingsWindow(viewModel, appConfigProvider);
            settingsWindow.Owner = GetMainWindow();
            settingsWindow.ShowDialog();
        }

        public void ShowUpdateWindow()
        {
            var viewModel = _serviceProvider.GetRequiredService<UpdateViewModel>();
            var updateWindow = new Views.UpdateWindow(viewModel);
            updateWindow.Owner = GetMainWindow();
            updateWindow.ShowDialog();
        }

        public void ShowDeploymentDetailDialog(string planName, List<SoftwareDisplayItem> items)
        {
            var viewModel = ActivatorUtilities.CreateInstance<DeploymentDetailViewModel>(_serviceProvider, planName, items);
            var detailDialog = new Views.DeploymentDetailDialog(viewModel);
            detailDialog.Owner = GetMainWindow();
            detailDialog.ShowDialog();
        }

        public bool ShowConfirm(string message, string title)
        {
            return Controls.CustomDialogWindow.ShowConfirm(message, title);
        }

        public void ShowInfo(string message, string title)
        {
            Controls.CustomDialogWindow.ShowInfo(message, title);
        }

        public void ShowWarning(string message, string title)
        {
            Controls.CustomDialogWindow.ShowWarning(message, title);
        }

        public void ShowError(string message, string title)
        {
            Controls.CustomDialogWindow.ShowError(message, title);
        }

        public void ShowSystemDetailWindow()
        {
            var viewModel = _serviceProvider.GetRequiredService<SystemDetailViewModel>();
            _systemDetailWindow = new Views.SystemDetailWindow
            {
                DataContext = viewModel,
                Owner = GetMainWindow()
            };
            _systemDetailWindow.ShowDialog();
        }

        public void CloseSystemDetailWindow()
        {
            _systemDetailWindow?.Close();
            _systemDetailWindow = null;
        }
    }
}

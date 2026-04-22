using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using SmartDeployTool.Models;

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
        private readonly IDeploymentConfigService _configService;
        private readonly IInstallExecutor _executor;
        private readonly ICpuDetectionService _cpuDetectionService;
        private readonly ISettingsService _settingsService;
        private readonly ILogService _logService;
        private readonly IDeploymentPlanBuilder _planBuilder;
        private readonly ISystemOptimizationService _optimizationService;
        private readonly IServiceProvider _serviceProvider;
        private Views.SystemDetailWindow? _systemDetailWindow;

        private System.Windows.Window? GetMainWindow() => System.Windows.Application.Current?.MainWindow;

        public DialogService(
            IDeploymentConfigService configService,
            IInstallExecutor executor,
            ICpuDetectionService cpuDetectionService,
            ISettingsService settingsService,
            ILogService logService,
            IDeploymentPlanBuilder planBuilder,
            ISystemOptimizationService optimizationService,
            IServiceProvider serviceProvider)
        {
            _configService = configService;
            _executor = executor;
            _cpuDetectionService = cpuDetectionService;
            _settingsService = settingsService;
            _logService = logService;
            _planBuilder = planBuilder;
            _optimizationService = optimizationService;
            _serviceProvider = serviceProvider;
        }

        public void ShowFlowDeploymentDialog(DeploymentPlan plan)
        {
            var dialog = new Views.FlowDeploymentDialog(_configService, plan, _cpuDetectionService, this);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowSingleItemDialog(SingleItemConfig item)
        {
            var dialog = new Views.SingleItemDialog(item, this, _planBuilder);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowCustomDeploymentDialog()
        {
            var dialog = new Views.CustomDeploymentDialog(_configService, _cpuDetectionService, this, _planBuilder);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowDeploymentProgress(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            var progressWindow = new Views.DeploymentProgressWindow(_executor, plan, userSelections);
            progressWindow.Owner = GetMainWindow();
            progressWindow.ShowDialog();
        }

        public void ShowSettingsWindow()
        {
            var settingsWindow = new Views.SettingsWindow(_settingsService, _logService);
            settingsWindow.Owner = GetMainWindow();
            settingsWindow.ShowDialog();
        }

        public void ShowUpdateWindow()
        {
            var viewModel = _serviceProvider.GetRequiredService<ViewModels.UpdateViewModel>();
            var updateWindow = new Views.UpdateWindow(viewModel);
            updateWindow.Owner = GetMainWindow();
            updateWindow.ShowDialog();
        }

        public void ShowDeploymentDetailDialog(string planName, List<SoftwareDisplayItem> items)
        {
            var detailDialog = new Views.DeploymentDetailDialog(planName, items);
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
            var viewModel = _serviceProvider.GetRequiredService<ViewModels.SystemDetailViewModel>();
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

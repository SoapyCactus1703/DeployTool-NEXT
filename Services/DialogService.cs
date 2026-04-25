using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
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
            var viewModel = new FlowDeploymentViewModel(_configService, plan, _cpuDetectionService, this);
            var dialog = new Views.FlowDeploymentDialog(viewModel);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowSingleItemDialog(SingleItemConfig item)
        {
            // 特殊处理：WPS 激活直接显示密码输入框
            if (item.Id == "wps_activation")
            {
                var appConfigProvider = _serviceProvider.GetService(typeof(IAppConfigProvider)) as IAppConfigProvider;
                appConfigProvider?.Reload();
                var encryptedKey = appConfigProvider?.WpsActivationKey;
                
                if (string.IsNullOrEmpty(encryptedKey))
                {
                    ShowError("未配置 WPS 激活码", "错误");
                    return;
                }

                var dialog = new Views.WpsActivationDialog(encryptedKey)
                {
                    Owner = GetMainWindow()
                };
                dialog.ShowDialog();
                return;
            }

            // 其他单项功能正常显示确认对话框
            var normalDialog = new Views.SingleItemDialog(item, this, _planBuilder);
            normalDialog.Owner = GetMainWindow();
            normalDialog.ShowDialog();
        }

        public void ShowCustomDeploymentDialog()
        {
            var viewModel = new CustomDeploymentViewModel(_configService, _cpuDetectionService, this, _planBuilder);
            var dialog = new Views.CustomDeploymentDialog(viewModel);
            dialog.Owner = GetMainWindow();
            dialog.ShowDialog();
        }

        public void ShowDeploymentProgress(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            var viewModel = new DeploymentProgressViewModel(_executor, this, plan, userSelections);
            var progressWindow = new Views.DeploymentProgressWindow(viewModel);
            progressWindow.Owner = GetMainWindow();
            progressWindow.ShowDialog();
        }

        public void ShowSettingsWindow()
        {
            var settingsWindow = new Views.SettingsWindow(_settingsService, _logService, (IAppConfigProvider)_serviceProvider.GetService(typeof(IAppConfigProvider))!);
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

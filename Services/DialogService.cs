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
        bool IsDialogOpen { get; }
        event Action? DialogStateChanged;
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
        private readonly IDialogViewFactory _viewFactory;
        private System.Windows.Window? _systemDetailWindow;
        private int _dialogCount;

        public bool IsDialogOpen => _dialogCount > 0;
        public event Action? DialogStateChanged;

        private System.Windows.Window? GetMainWindow() => System.Windows.Application.Current?.MainWindow;

        public DialogService(IServiceProvider serviceProvider, IDialogViewFactory viewFactory)
        {
            _serviceProvider = serviceProvider;
            _viewFactory = viewFactory;
        }

        private void PushDialog()
        {
            _dialogCount++;
            DialogStateChanged?.Invoke();
        }

        private void PopDialog()
        {
            if (_dialogCount > 0)
                _dialogCount--;
            DialogStateChanged?.Invoke();
        }

        private void ShowDialogWithOverlay(Func<System.Windows.Window> createDialog)
        {
            var mainWindow = GetMainWindow();

            PushDialog();

            try
            {
                var dialog = createDialog();
                dialog.Owner = mainWindow;
                dialog.ShowDialog();
            }
            finally
            {
                PopDialog();
            }
        }

        public void ShowFlowDeploymentDialog(DeploymentPlan plan)
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = ActivatorUtilities.CreateInstance<FlowDeploymentViewModel>(_serviceProvider, plan);
                return (System.Windows.Window)_viewFactory.CreateFlowDeploymentDialog(viewModel);
            });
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

                ShowDialogWithOverlay(() =>
                {
                    var viewModel = ActivatorUtilities.CreateInstance<WpsActivationViewModel>(_serviceProvider, encryptedKeyBytes);
                    return (System.Windows.Window)_viewFactory.CreateWpsActivationDialog(viewModel);
                });

                Array.Clear(encryptedKeyBytes, 0, encryptedKeyBytes.Length);
                return;
            }

            ShowDialogWithOverlay(() =>
            {
                var singleItemViewModel = ActivatorUtilities.CreateInstance<SingleItemViewModel>(_serviceProvider, item);
                return (System.Windows.Window)_viewFactory.CreateSingleItemDialog(singleItemViewModel);
            });
        }

        public void ShowCustomDeploymentDialog()
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = _serviceProvider.GetRequiredService<CustomDeploymentViewModel>();
                return (System.Windows.Window)_viewFactory.CreateCustomDeploymentDialog(viewModel);
            });
        }

        public void ShowDeploymentProgress(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = ActivatorUtilities.CreateInstance<DeploymentProgressViewModel>(_serviceProvider, plan, userSelections);
                return (System.Windows.Window)_viewFactory.CreateDeploymentProgressWindow(viewModel);
            });
        }

        public void ShowSettingsWindow()
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = _serviceProvider.GetRequiredService<SettingsViewModel>();
                var appConfigProvider = _serviceProvider.GetRequiredService<IAppConfigProvider>();
                return (System.Windows.Window)_viewFactory.CreateSettingsWindow(viewModel, appConfigProvider);
            });
        }

        public void ShowUpdateWindow()
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = _serviceProvider.GetRequiredService<UpdateViewModel>();
                return (System.Windows.Window)_viewFactory.CreateUpdateWindow(viewModel);
            });
        }

        public void ShowDeploymentDetailDialog(string planName, List<SoftwareDisplayItem> items)
        {
            ShowDialogWithOverlay(() =>
            {
                var viewModel = ActivatorUtilities.CreateInstance<DeploymentDetailViewModel>(_serviceProvider, planName, items);
                return (System.Windows.Window)_viewFactory.CreateDeploymentDetailDialog(viewModel);
            });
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
            ShowDialogWithOverlay(() =>
            {
                var viewModel = _serviceProvider.GetRequiredService<SystemDetailViewModel>();
                _systemDetailWindow = (System.Windows.Window)_viewFactory.CreateSystemDetailWindow();
                _systemDetailWindow.DataContext = viewModel;
                return _systemDetailWindow;
            });
        }

        public void CloseSystemDetailWindow()
        {
            _systemDetailWindow?.Close();
            _systemDetailWindow = null;
        }
    }
}

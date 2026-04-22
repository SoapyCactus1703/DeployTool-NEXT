using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SmartDeployTool.Controls;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;
using SmartDeployTool.Views;

namespace SmartDeployTool
{
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;
        private ILogService? _logService;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += App_DispatcherUnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            try
            {
                var services = new ServiceCollection();
                ConfigureServices(services);
                _serviceProvider = services.BuildServiceProvider();
                _logService = _serviceProvider.GetRequiredService<ILogService>();

                ViewModelBase.SetGlobalExceptionHandler(ex =>
                {
                    _logService?.LogError($"ViewModel未处理异常: {ex.Message}\n{ex.StackTrace}");
                });

                var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
                mainWindow.Show();

                _ = CheckForUpdateOnStartupAsync();
            }
            catch (Exception ex)
            {
                CustomDialogWindow.ShowError($"启动错误: {ex.Message}", "错误", detail: $"异常类型: {ex.GetType().FullName}\n\n{ex.StackTrace}");
                Shutdown();
            }
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            _logService?.LogError($"UI线程异常: {e.Exception.Message}\n{e.Exception.StackTrace}");
            CustomDialogWindow.ShowError($"程序发生错误: {e.Exception.Message}", "错误", detail: $"异常类型: {e.Exception.GetType().FullName}\n\n{e.Exception.StackTrace}");
            e.Handled = true;
        }

        private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            _logService?.LogError($"后台任务异常: {e.Exception.Message}\n{e.Exception.StackTrace}");
            e.SetObserved();
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                _logService?.LogError($"未处理异常: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<IAppConfigProvider, AppConfigProvider>();
            services.AddSingleton<ILogService, LogService>();
            services.AddSingleton<IPawnIOService, PawnIOService>();
            services.AddSingleton<IHardwareMonitorService, HardwareMonitorService>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<ISystemOptimizationService, SystemOptimizationService>();
            services.AddSingleton<IUpdateService, UpdateService>();
            services.AddSingleton<INetworkConfigService, NetworkConfigService>();
            services.AddSingleton<IDeploymentConfigService, DeploymentConfigService>();
            services.AddSingleton<IInstallExecutor, InstallExecutor>();
            services.AddSingleton<ICpuDetectionService, CpuDetectionService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IDeploymentPlanBuilder, DeploymentPlanBuilder>();
            services.AddSingleton<ISdioService, SdioService>();
            services.AddSingleton<IServerConnectionService, ServerConnectionService>();

            services.AddSingleton<MainViewModel>();
            services.AddSingleton<SystemOverviewViewModel>();
            services.AddSingleton<DeploymentViewModel>();
            services.AddSingleton<OptimizationViewModel>();
            services.AddSingleton<DriverInstallViewModel>();
            services.AddTransient<UpdateViewModel>();
            services.AddTransient<SystemDetailViewModel>();

            services.AddSingleton<MainWindow>();
        }

        private async Task CheckForUpdateOnStartupAsync()
        {
            try
            {
                await Task.Delay(3000);

                var updateService = _serviceProvider?.GetRequiredService<IUpdateService>();
                var dialogService = _serviceProvider?.GetRequiredService<IDialogService>();

                if (updateService == null || dialogService == null) return;

                var updateInfo = await updateService.CheckForUpdateAsync();

                if (updateInfo != null)
                {
                    var hasUpdate = !string.IsNullOrEmpty(updateInfo.DownloadUrl) &&
                                    updateService.IsNewerVersion(updateInfo.Version, updateService.CurrentVersion);

                    if (hasUpdate)
                    {
                        await Current.Dispatcher.InvokeAsync(() =>
                        {
                            if (dialogService.ShowConfirm(
                                $"发现新版本 v{updateInfo.Version}！\n\n" +
                                $"发布日期: {updateInfo.ReleaseDate?.ToString("yyyy-MM-dd") ?? "未知"}\n\n" +
                                "是否前往更新？",
                                "发现新版本"))
                            {
                                dialogService.ShowUpdateWindow();
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"检查更新失败: {ex.Message}");
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_serviceProvider is IDisposable disposable)
            {
                disposable.Dispose();
            }
            base.OnExit(e);
        }
    }
}

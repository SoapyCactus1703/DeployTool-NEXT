using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SmartDeployTool.Constants;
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

        public IServiceProvider? ServiceProvider => _serviceProvider;

        private const string DisableStylusAndTouchSwitch = "Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport";

        static App()
        {
            AppContext.SetSwitch(DisableStylusAndTouchSwitch, true);
        }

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

                var themeService = _serviceProvider.GetRequiredService<IThemeService>();
                var configProvider = _serviceProvider.GetRequiredService<IAppConfigProvider>();
                themeService.ApplyTheme(configProvider.Configuration.Appearance?.Theme ?? "light");

                mainWindow.Show();

                ApplyTouchOptimizations();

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
            if (e.Exception is NullReferenceException nre
                && nre.StackTrace?.Contains("WispStylusDevice") == true)
            {
                _logService?.LogWarning($"WPF触控管线内部异常(已忽略): {nre.Message}\n{nre.StackTrace}");
                e.Handled = true;
                return;
            }

            var innerMsg = e.Exception.InnerException?.Message ?? "";
            var innerStack = e.Exception.InnerException?.StackTrace ?? "";
            _logService?.LogError($"UI线程异常: {e.Exception.Message}\nInnerException: {innerMsg}\n{e.Exception.StackTrace}\n--- Inner Stack ---\n{innerStack}");

            var detail = $"异常类型: {e.Exception.GetType().FullName}\n\n{e.Exception.StackTrace}";
            if (!string.IsNullOrEmpty(innerMsg))
                detail = $"内部异常: {innerMsg}\n\n{detail}";

            try
            {
                CustomDialogWindow.ShowError($"程序发生错误: {e.Exception.Message}", "错误", detail: detail);
            }
            catch
            {
                _logService?.LogError($"显示错误对话框失败，原始错误: {e.Exception.Message}");
            }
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
            services.AddHttpClient<IUpdateService, UpdateService>();
            services.AddSingleton<INetworkConfigService, NetworkConfigService>();
            services.AddSingleton<IDeploymentConfigService, DeploymentConfigService>();
            services.AddSingleton<IConfigValidationService, ConfigValidationService>();
            services.AddSingleton<IInstallExecutor, InstallExecutor>();
            services.AddSingleton<ICpuDetectionService, CpuDetectionService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IDialogViewFactory, DialogViewFactory>();
            services.AddSingleton<IInstallStrategy, NsisInstallStrategy>();
            services.AddSingleton<IInstallStrategy, AppxInstallStrategy>();
            services.AddSingleton<IInstallStrategy, BatchInstallStrategy>();
            services.AddSingleton<IInstallStrategy, MigrateUsersInstallStrategy>();
            services.AddSingleton<IInstallStrategy, OpenTxtInstallStrategy>();
            services.AddSingleton<IInstallStrategy, InfDriverInstallStrategy>();
            services.AddSingleton<IInstallStrategy, ManualInstallStrategy>();
            services.AddSingleton<IInstallStrategyResolver, InstallStrategyResolver>();
            services.AddSingleton<IDeploymentPlanBuilder, DeploymentPlanBuilder>();
            services.AddSingleton<ISdioService, SdioService>();
            services.AddSingleton<IServerConnectionService, ServerConnectionService>();
            services.AddSingleton<ITouchInteractionService, TouchInteractionService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IDispatcherService, WpfDispatcherService>();
            services.AddSingleton<IWpsActivationService, WpsActivationService>();

            services.AddSingleton<IAppInitializationService, AppInitializationService>();
            services.AddSingleton<IHardwareUpdateService, HardwareUpdateService>();
            services.AddSingleton<INavigationService>(sp =>
            {
                var pageMap = new Dictionary<int, ViewModelBase>
                {
                    [1] = sp.GetRequiredService<SystemOverviewViewModel>(),
                    [2] = sp.GetRequiredService<DeploymentViewModel>(),
                    [3] = sp.GetRequiredService<OptimizationViewModel>(),
                    [4] = sp.GetRequiredService<DriverInstallViewModel>()
                };
                var initActions = new Dictionary<int, Func<Task>?>
                {
                    [4] = sp.GetRequiredService<DriverInstallViewModel>().InitializeAsync
                };
                return new NavigationService(sp.GetRequiredService<ILogService>(), pageMap, initActions);
            });

            services.AddSingleton<SystemOverviewViewModel>();
            services.AddSingleton<DeploymentViewModel>();
            services.AddSingleton<OptimizationViewModel>();
            services.AddSingleton<DriverInstallViewModel>();
            services.AddSingleton<InitializationViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<UpdateViewModel>();
            services.AddTransient<SystemDetailViewModel>();
            services.AddTransient<CustomDeploymentViewModel>();
            services.AddTransient<FlowDeploymentViewModel>();
            services.AddTransient<DeploymentProgressViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<WpsActivationViewModel>();
            services.AddTransient<SingleItemViewModel>();

            services.AddSingleton<MainWindow>();
        }

        private async Task CheckForUpdateOnStartupAsync()
        {
            try
            {
                var configProvider = _serviceProvider?.GetRequiredService<IAppConfigProvider>();
                if (configProvider == null) return;

                await Task.Delay(configProvider.CheckDelayMs);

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

        private void ApplyTouchOptimizations()
        {
            if (TouchDetectionService.IsTouchDevice())
            {
                try
                {
                    var touchResources = new ResourceDictionary
                    {
                        Source = new Uri("Themes/TouchOverrides.xaml", UriKind.Relative)
                    };
                    Current.Resources.MergedDictionaries.Add(touchResources);
                    _logService?.LogInfo("检测到触摸设备，已加载触摸优化资源");
                }
                catch (Exception ex)
                {
                    _logService?.LogError($"加载触摸优化资源失败: {ex.Message}");
                }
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

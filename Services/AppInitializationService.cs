using System;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Models;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Services
{
    public interface IAppInitializationService
    {
        event Action<string, double>? ProgressChanged;
        event Action? InitializationCompleted;
        event Action<PawnIOInstallResult?>? DriverInstallWarning;
        bool IsInitializing { get; }
        double Progress { get; }
        string Status { get; }
        Task InitializeAsync(CancellationToken cancellationToken);
    }

    public class AppInitializationService : IAppInitializationService, IDisposable
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IPawnIOService _pawnIOService;
        private readonly IHardwareMonitorService _hardwareMonitor;
        private readonly IUpdateService _updateService;
        private readonly ILogService _logService;
        private readonly IDispatcherService _dispatcherService;
        private readonly SystemOverviewViewModel _systemOverviewViewModel;
        private readonly DeploymentViewModel _deploymentViewModel;
        private CancellationTokenSource? _cts;

        private volatile bool _isInitializing = true;
        private string _status = "正在初始化...";
        private double _targetProgress;
        private PawnIOInstallResult? _driverInstallResult;

        private const int TotalInitSteps = 11;

        public bool IsInitializing => _isInitializing;
        public double Progress => _targetProgress;
        public string Status => _status;

        public event Action<string, double>? ProgressChanged;
        public event Action? InitializationCompleted;
        public event Action<PawnIOInstallResult?>? DriverInstallWarning;

        public AppInitializationService(
            IDeploymentConfigService configService,
            IPawnIOService pawnIOService,
            IHardwareMonitorService hardwareMonitor,
            IUpdateService updateService,
            ILogService logService,
            IDispatcherService dispatcherService,
            SystemOverviewViewModel systemOverviewViewModel,
            DeploymentViewModel deploymentViewModel)
        {
            _configService = configService;
            _pawnIOService = pawnIOService;
            _hardwareMonitor = hardwareMonitor;
            _updateService = updateService;
            _logService = logService;
            _dispatcherService = dispatcherService;
            _systemOverviewViewModel = systemOverviewViewModel;
            _deploymentViewModel = deploymentViewModel;
        }

        public async Task InitializeAsync(CancellationToken cancellationToken)
        {
            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            try
            {
                await UpdateProgressAsync("正在初始化...", 0);

                await InitializeConfigAsync(1, _cts.Token);
                await InitializePawnIOAsync(2, _cts.Token);
                await InitializeHardwareMonitorAsync(3, 9, _cts.Token);
                await InitializeSystemOverviewAsync(10, _cts.Token);
                await FinalizeInitializationAsync(11, _cts.Token);

                await UpdateProgressAsync("初始化完成", 100);
                _logService.LogInfo("应用程序初始化完成");

                await Task.Delay(400, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                _logService.LogInfo("应用程序初始化已取消");
            }
            catch (Exception ex)
            {
                _logService.LogError($"初始化失败: {ex.Message}");
                await UpdateProgressAsync($"初始化失败: {ex.Message}", 100);
                await Task.Delay(1000);
            }
            finally
            {
                _isInitializing = false;
                DriverInstallWarning?.Invoke(_driverInstallResult);
                InitializationCompleted?.Invoke();

                _ = SafeInitAsync(_deploymentViewModel.InitializeAsync);
            }
        }

        private async Task UpdateProgressAsync(string status, double targetProgress)
        {
            _status = status;
            _targetProgress = targetProgress;
            ProgressChanged?.Invoke(status, targetProgress);
        }

        private int CalcProgress(int step)
        {
            return (int)((double)step / TotalInitSteps * 95);
        }

        private async Task InitializeConfigAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在初始化配置...", CalcProgress(step));
            _logService.LogInfo("正在初始化配置...");
            await _configService.InitializeAsync();
        }

        private async Task InitializePawnIOAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在检测系统环境...", CalcProgress(step));
            _logService.LogInfo("正在检测系统环境...");

            var pawnIOInstalled = _pawnIOService.IsPawnIOInstalled();
            _logService.LogInfo($"PawnIO驱动状态: {(pawnIOInstalled ? "已安装" : "未安装")}");

            if (!pawnIOInstalled)
            {
                await UpdateProgressAsync("正在安装 PawnIO 驱动...", CalcProgress(step) + 5);
                _logService.LogInfo("开始安装 PawnIO 驱动...");
                var installResult = await _pawnIOService.InstallPawnIOAsync(ct);

                if (installResult == PawnIOInstallResult.Success)
                {
                    await UpdateProgressAsync("驱动安装成功，正在等待系统响应...", CalcProgress(step) + 10);
                    _logService.LogInfo("PawnIO 驱动安装成功");
                    await Task.Delay(3000, ct);
                }
                else if (installResult == PawnIOInstallResult.AlreadyInstalled)
                {
                    await UpdateProgressAsync("PawnIO 驱动已安装", CalcProgress(step) + 10);
                }
                else
                {
                    _driverInstallResult = installResult;
                    await UpdateProgressAsync("驱动安装失败，继续加载...", CalcProgress(step) + 10);
                    _logService.LogWarning($"PawnIO 驱动安装失败: {installResult}");
                }
            }
            else
            {
                await UpdateProgressAsync("PawnIO 驱动已安装", CalcProgress(step) + 5);
            }
        }

        private async Task InitializeHardwareMonitorAsync(int stepStart, int stepEnd, CancellationToken ct)
        {
            var subSteps = new string[]
            {
                "正在初始化硬件监控...",
                "正在检测 CPU...",
                "正在检测内存...",
                "正在检测显卡...",
                "正在检测磁盘...",
                "正在检测网络...",
                "正在检测传感器...",
            };

            var startProgress = CalcProgress(stepStart);
            var endProgress = CalcProgress(stepEnd);
            var progressRange = endProgress - startProgress;
            var stepDurationMs = 3000 / subSteps.Length;
            var smoothIntervalMs = 50;
            var stepsPerSubStep = stepDurationMs / smoothIntervalMs;

            var initTask = Task.Run(() =>
            {
                _hardwareMonitor.InitializeAsync().GetAwaiter().GetResult();
                _hardwareMonitor.Update();
            });

            for (int i = 0; i < subSteps.Length; i++)
            {
                _logService.LogInfo(subSteps[i]);

                var stepStartProgress = startProgress + (int)(progressRange * ((double)i / subSteps.Length));
                var stepEndProgress = startProgress + (int)(progressRange * ((double)(i + 1) / subSteps.Length));
                var progressIncrement = (stepEndProgress - stepStartProgress) / (double)stepsPerSubStep;

                for (int j = 0; j < stepsPerSubStep; j++)
                {
                    var progress = (int)(stepStartProgress + progressIncrement * j);
                    await UpdateProgressAsync(subSteps[i], progress);
                    await Task.Delay(smoothIntervalMs, ct);
                }
            }

            await initTask;
            _logService.LogInfo("硬件监控初始化完成");
        }

        private async Task InitializeSystemOverviewAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在加载系统概况...", CalcProgress(step));
            _logService.LogInfo("正在加载系统概况...");

            await _dispatcherService.InvokeAsync(() =>
            {
                _systemOverviewViewModel.InitializeData();
                _systemOverviewViewModel.UpdateData();
            });
        }

        private async Task FinalizeInitializationAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在完成初始化...", CalcProgress(step));

            if (_updateService.HasOldBackup())
            {
                _updateService.DeleteOldBackup();
            }

            _logService.LogInfo("数据更新定时器已启动");
        }

        private async Task SafeInitAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _logService.LogError($"异步初始化异常: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
    }
}

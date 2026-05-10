using System;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Services
{
    public interface IHardwareUpdateService : IDisposable
    {
        void Start();
        void Stop();
    }

    public class HardwareUpdateService : IHardwareUpdateService
    {
        private readonly IHardwareMonitorService _hardwareMonitor;
        private readonly IDispatcherService _dispatcherService;
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private readonly SystemOverviewViewModel _systemOverviewViewModel;
        private System.Timers.Timer? _updateTimer;
        private volatile bool _disposed;

        public HardwareUpdateService(
            IHardwareMonitorService hardwareMonitor,
            IDispatcherService dispatcherService,
            ILogService logService,
            IAppConfigProvider appConfigProvider,
            SystemOverviewViewModel systemOverviewViewModel)
        {
            _hardwareMonitor = hardwareMonitor;
            _dispatcherService = dispatcherService;
            _logService = logService;
            _appConfigProvider = appConfigProvider;
            _systemOverviewViewModel = systemOverviewViewModel;
        }

        private int UpdateIntervalMs => _appConfigProvider.HardwareUpdateIntervalMs;

        public void Start()
        {
            if (_disposed) return;

            _updateTimer?.Stop();
            _updateTimer?.Dispose();

            _updateTimer = new System.Timers.Timer(UpdateIntervalMs);
            _updateTimer.Elapsed += UpdateTimer_Elapsed;
            _updateTimer.AutoReset = true;
            _updateTimer.Start();
        }

        public void Stop()
        {
            _updateTimer?.Stop();
            _updateTimer?.Dispose();
            _updateTimer = null;
        }

        private async void UpdateTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            if (_disposed) return;

            try
            {
                await UpdateHardwareDataAsync();
                if (_updateTimer != null && _updateTimer.Interval != UpdateIntervalMs)
                {
                    _updateTimer.Interval = UpdateIntervalMs;
                }
            }
            catch (OperationCanceledException) { _logService?.LogInfo("硬件监控更新已取消"); }
            catch (ObjectDisposedException) { _updateTimer?.Stop(); }
            catch (Exception ex)
            {
                _logService.LogError($"数据更新错误: {ex.Message}");
                if (_updateTimer != null)
                {
                    _updateTimer.Interval = UpdateIntervalMs * 5;
                }
            }
        }

        private async Task UpdateHardwareDataAsync()
        {
            await Task.Run(() => _hardwareMonitor.Update()).ConfigureAwait(false);

            await _dispatcherService.InvokeAsync(() =>
            {
                _systemOverviewViewModel.UpdateData();
            }, System.Windows.Threading.DispatcherPriority.Background);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }
    }
}

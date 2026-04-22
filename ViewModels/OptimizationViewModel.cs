using System;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class OptimizationViewModel : ViewModelBase
    {
        private readonly ISystemOptimizationService _optimizationService;
        private readonly IDialogService _dialogService;
        private readonly DispatcherTimer _refreshTimer;
        private int _selectedPowerPlanIndex;
        private int _selectedAutoUpdateIndex;
        private int _selectedHibernateIndex;
        private int _selectedUacIndex;
        private bool _isInitialized = false;
        private bool _isRefreshing = false;

        public int SelectedPowerPlanIndex
        {
            get => _selectedPowerPlanIndex;
            set
            {
                if (SetProperty(ref _selectedPowerPlanIndex, value))
                {
                    if (_isInitialized && !_isRefreshing)
                    {
                        _ = SetPowerPlanAsync(value);
                    }
                }
            }
        }

        public int SelectedAutoUpdateIndex
        {
            get => _selectedAutoUpdateIndex;
            set
            {
                if (SetProperty(ref _selectedAutoUpdateIndex, value))
                {
                    if (_isInitialized && !_isRefreshing)
                    {
                        _ = SetAutoUpdateAsync(value);
                    }
                }
            }
        }

        public int SelectedHibernateIndex
        {
            get => _selectedHibernateIndex;
            set
            {
                if (SetProperty(ref _selectedHibernateIndex, value))
                {
                    if (_isInitialized && !_isRefreshing)
                    {
                        _ = SetHibernateAsync(value);
                    }
                }
            }
        }

        public int SelectedUacIndex
        {
            get => _selectedUacIndex;
            set
            {
                if (SetProperty(ref _selectedUacIndex, value))
                {
                    if (_isInitialized && !_isRefreshing)
                    {
                        _ = SetUacAsync(value);
                    }
                }
            }
        }

        public ICommand CleanTempCommand { get; }
        public ICommand ResetHostsCommand { get; }
        public ICommand CleanWindowsUpdateCacheCommand { get; }
        public ICommand FlushDnsCommand { get; }
        public ICommand CleanThumbnailCacheCommand { get; }
        public ICommand RestartExplorerCommand { get; }
        public ICommand CleanUpdateResidueCommand { get; }
        public ICommand ResetLspCommand { get; }

        public OptimizationViewModel(ISystemOptimizationService optimizationService, IDialogService dialogService)
        {
            _optimizationService = optimizationService;
            _dialogService = dialogService;

            CleanTempCommand = new AsyncRelayCommand(ExecuteCleanTempAsync);
            ResetHostsCommand = new AsyncRelayCommand(ExecuteResetHostsAsync);
            CleanWindowsUpdateCacheCommand = new AsyncRelayCommand(ExecuteCleanWindowsUpdateCacheAsync);
            FlushDnsCommand = new AsyncRelayCommand(ExecuteFlushDnsAsync);
            CleanThumbnailCacheCommand = new AsyncRelayCommand(ExecuteCleanThumbnailCacheAsync);
            RestartExplorerCommand = new AsyncRelayCommand(ExecuteRestartExplorerAsync);
            CleanUpdateResidueCommand = new AsyncRelayCommand(ExecuteCleanUpdateResidueAsync);
            ResetLspCommand = new AsyncRelayCommand(ExecuteResetLspAsync);

            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            _refreshTimer.Tick += RefreshTimer_Tick;

            _ = InitializeCurrentSettingsAsync();
            _refreshTimer.Start();
        }

        public override void Dispose()
        {
            _refreshTimer?.Stop();
            base.Dispose();
        }

        private async void RefreshTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                await RefreshSystemStatusAsync();
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        private async Task InitializeCurrentSettingsAsync()
        {
            _isRefreshing = true;

            var currentPlan = await _optimizationService.GetCurrentPowerPlanAsync();
            _selectedPowerPlanIndex = currentPlan switch
            {
                "High Performance" => 0,
                "Power Saver" => 2,
                _ => 1
            };

            _selectedAutoUpdateIndex = await _optimizationService.IsAutoUpdateEnabledAsync() ? 1 : 0;
            _selectedHibernateIndex = await _optimizationService.IsHibernateEnabledAsync() ? 1 : 0;
            _selectedUacIndex = await _optimizationService.IsUacEnabledAsync() ? 1 : 0;

            OnPropertyChanged(nameof(SelectedPowerPlanIndex));
            OnPropertyChanged(nameof(SelectedAutoUpdateIndex));
            OnPropertyChanged(nameof(SelectedHibernateIndex));
            OnPropertyChanged(nameof(SelectedUacIndex));

            _isRefreshing = false;
            _isInitialized = true;
        }

        private async Task RefreshSystemStatusAsync()
        {
            _isRefreshing = true;

            var currentPlan = await _optimizationService.GetCurrentPowerPlanAsync();
            var newPowerIndex = currentPlan switch
            {
                "High Performance" => 0,
                "Power Saver" => 2,
                _ => 1
            };

            if (_selectedPowerPlanIndex != newPowerIndex)
            {
                _selectedPowerPlanIndex = newPowerIndex;
                OnPropertyChanged(nameof(SelectedPowerPlanIndex));
            }

            var newAutoUpdateIndex = await _optimizationService.IsAutoUpdateEnabledAsync() ? 1 : 0;
            if (_selectedAutoUpdateIndex != newAutoUpdateIndex)
            {
                _selectedAutoUpdateIndex = newAutoUpdateIndex;
                OnPropertyChanged(nameof(SelectedAutoUpdateIndex));
            }

            var newHibernateIndex = await _optimizationService.IsHibernateEnabledAsync() ? 1 : 0;
            if (_selectedHibernateIndex != newHibernateIndex)
            {
                _selectedHibernateIndex = newHibernateIndex;
                OnPropertyChanged(nameof(SelectedHibernateIndex));
            }

            var newUacIndex = await _optimizationService.IsUacEnabledAsync() ? 1 : 0;
            if (_selectedUacIndex != newUacIndex)
            {
                _selectedUacIndex = newUacIndex;
                OnPropertyChanged(nameof(SelectedUacIndex));
            }

            _isRefreshing = false;
        }

        private async Task ExecuteCleanTempAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将清理以下位置的临时文件：\n\n" +
                "• 用户临时文件夹 (%TEMP%)\n" +
                "• Windows临时文件夹\n\n" +
                "部分正在使用的文件可能无法删除。\n\n" +
                "确定要执行吗？",
                "清理临时文件"))
                return;

            await _optimizationService.CleanTempFilesAsync();
            _dialogService.ShowInfo("临时文件清理完成！", "完成");
        }

        private async Task ExecuteResetHostsAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将重置HOSTS文件为Windows默认内容。\n\n" +
                "当前的HOSTS文件内容将被覆盖，此操作不可撤销。\n\n" +
                "确定要执行吗？",
                "重置HOSTS"))
                return;

            await _optimizationService.ResetHostsFileAsync();
            _dialogService.ShowInfo("HOSTS文件已重置为默认内容！", "完成");
        }

        private async Task ExecuteCleanWindowsUpdateCacheAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将执行以下操作：\n\n" +
                "• 停止 BITS 后台智能传输服务\n" +
                "• 停止 Windows Update 服务\n" +
                "• 清理 SoftwareDistribution\\Download 缓存\n" +
                "• 重新启动相关服务\n\n" +
                "如果正在下载更新，可能会导致更新失败。\n\n" +
                "确定要执行吗？",
                "清理系统缓存"))
                return;

            await _optimizationService.CleanWindowsUpdateCacheAsync();
            _dialogService.ShowInfo("Windows更新缓存清理完成！", "完成");
        }

        private async Task ExecuteFlushDnsAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将刷新DNS解析缓存。\n\n" +
                "这可以解决部分网络连接问题。\n\n" +
                "确定要执行吗？",
                "清理DNS缓存"))
                return;

            await _optimizationService.FlushDnsAsync();
            _dialogService.ShowInfo("DNS缓存已清理！", "完成");
        }

        private async Task ExecuteCleanThumbnailCacheAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将清理Windows缩略图缓存文件。\n\n" +
                "缓存会在下次浏览图片时自动重建。\n\n" +
                "确定要执行吗？",
                "清理缩略图缓存"))
                return;

            await _optimizationService.CleanThumbnailCacheAsync();
            _dialogService.ShowInfo("缩略图缓存清理完成！", "完成");
        }

        private async Task ExecuteRestartExplorerAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将重启Windows资源管理器进程。\n\n" +
                "• 桌面临时会闪烁一下\n" +
                "• 任务栏和桌面图标会重新加载\n" +
                "• 未保存的文件夹窗口状态可能丢失\n\n" +
                "确定要执行吗？",
                "重启资源管理器"))
                return;

            await _optimizationService.RestartExplorerAsync();
        }

        private async Task ExecuteCleanUpdateResidueAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将清理以下位置的更新残留文件：\n\n" +
                "• SoftwareDistribution\\Download\n" +
                "• WinSxS\\Backup\n" +
                "• Windows\\Temp\n\n" +
                "此操作会停止相关服务，完成后自动恢复。\n\n" +
                "确定要执行吗？",
                "清理更新残留"))
                return;

            await _optimizationService.CleanUpdateResidueAsync();
            _dialogService.ShowInfo("更新残留文件清理完成！", "完成");
        }

        private async Task ExecuteResetLspAsync()
        {
            if (!_dialogService.ShowConfirm(
                "将执行以下网络重置操作：\n\n" +
                "• 重置 Winsock 目录\n" +
                "• 重置 IP 协议栈\n" +
                "• 刷新 DNS 缓存\n\n" +
                "此操作可以解决部分网络连接问题。\n" +
                "建议在操作完成后重启计算机。\n\n" +
                "确定要执行吗？",
                "LSP修复/网络重置"))
                return;

            await _optimizationService.ResetLspAsync();
            _dialogService.ShowInfo("网络重置完成！\n\n建议重启计算机以使更改生效。", "完成");
        }

        private async Task SetPowerPlanAsync(int index)
        {
            var planName = index switch
            {
                0 => "高性能",
                1 => "平衡",
                2 => "节能",
                _ => "平衡"
            };

            if (!_dialogService.ShowConfirm(
                $"确定要将电源计划切换为【{planName}】吗？",
                "切换电源计划"))
            {
                await RefreshSystemStatusAsync();
                return;
            }

            var actualPlanName = index switch
            {
                0 => "High Performance",
                1 => "Balanced",
                2 => "Power Saver",
                _ => "Balanced"
            };
            await _optimizationService.SetPowerPlanAsync(actualPlanName);
            _dialogService.ShowInfo($"电源计划已切换为【{planName}】！", "完成");
        }

        private async Task SetAutoUpdateAsync(int index)
        {
            var status = index == 1 ? "开启" : "关闭";

            if (!_dialogService.ShowConfirm(
                $"确定要{status}Windows自动更新吗？",
                "Windows更新设置"))
            {
                await RefreshSystemStatusAsync();
                return;
            }

            if (index == 0)
                await _optimizationService.DisableAutoUpdateAsync();
            else
                await _optimizationService.EnableAutoUpdateAsync();

            _dialogService.ShowInfo($"Windows自动更新已{status}！", "完成");
        }

        private async Task SetHibernateAsync(int index)
        {
            var status = index == 1 ? "开启" : "关闭";

            if (!_dialogService.ShowConfirm(
                $"确定要{status}系统休眠吗？\n\n" +
                (index == 1 ? "开启休眠会占用与内存大小相当的磁盘空间。" : "关闭休眠可以释放磁盘空间，但将无法使用快速启动功能。"),
                "系统休眠设置"))
            {
                await RefreshSystemStatusAsync();
                return;
            }

            if (index == 0)
                await _optimizationService.DisableHibernateAsync();
            else
                await _optimizationService.EnableHibernateAsync();

            _dialogService.ShowInfo($"系统休眠已{status}！", "完成");
        }

        private async Task SetUacAsync(int index)
        {
            var status = index == 1 ? "开启" : "关闭";

            if (!_dialogService.ShowConfirm(
                $"确定要{status}用户账户控制(UAC)吗？\n\n" +
                (index == 0 ? "⚠️ 关闭UAC会降低系统安全性，可能导致恶意软件更容易运行。" : ""),
                "用户账户控制设置"))
            {
                await RefreshSystemStatusAsync();
                return;
            }

            if (index == 0)
                await _optimizationService.DisableUacAsync();
            else
                await _optimizationService.EnableUacAsync();

            _dialogService.ShowInfo($"用户账户控制已{status}！\n\n可能需要重启系统才能生效。", "完成");
        }
    }
}

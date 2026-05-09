using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using SmartDeployTool.Constants;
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
        private bool _isOperating;
        private CancellationTokenSource? _operationCts;

        public bool IsOperating
        {
            get => _isOperating;
            set => SetProperty(ref _isOperating, value);
        }

        private record OptimizationAction(
            string Name,
            string ConfirmMessage,
            string SuccessMessage,
            Func<CancellationToken, Task> ExecuteAsync
        );

        private record ToggleAction(
            string Name,
            string ConfirmTemplate,
            string SuccessTemplate,
            Func<int, CancellationToken, Task> ExecuteAsync,
            Func<Task<bool>> IsEnabledAsync,
            string WarningMessage
        );

        private readonly List<OptimizationAction> _optimizationActions;
        private readonly List<ToggleAction> _toggleActions;

        public int SelectedPowerPlanIndex
        {
            get => _selectedPowerPlanIndex;
            set
            {
                if (SetProperty(ref _selectedPowerPlanIndex, value))
                {
                    if (_isInitialized && !_isRefreshing && !_isOperating)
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
                    if (_isInitialized && !_isRefreshing && !_isOperating)
                    {
                        _ = ExecuteToggleAsync(_toggleActions[0], value);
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
                    if (_isInitialized && !_isRefreshing && !_isOperating)
                    {
                        _ = ExecuteToggleAsync(_toggleActions[1], value);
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
                    if (_isInitialized && !_isRefreshing && !_isOperating)
                    {
                        _ = ExecuteToggleAsync(_toggleActions[2], value);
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
        public ICommand LaunchEasySettingsCommand { get; }

        public OptimizationViewModel(ISystemOptimizationService optimizationService, IDialogService dialogService)
        {
            _optimizationService = optimizationService;
            _dialogService = dialogService;

            _optimizationActions = new List<OptimizationAction>
            {
                new("清理临时文件",
                    "将清理以下位置的临时文件：\n\n• 用户临时文件夹 (%TEMP%)\n• Windows临时文件夹\n\n部分正在使用的文件可能无法删除。\n\n确定要执行吗？",
                    "临时文件清理完成！",
                    ct => _optimizationService.CleanTempFilesAsync(ct)),
                new("重置HOSTS",
                    "将重置HOSTS文件为Windows默认内容。\n\n当前的HOSTS文件内容将被覆盖，此操作不可撤销。\n\n确定要执行吗？",
                    "HOSTS文件已重置为默认内容！",
                    ct => _optimizationService.ResetHostsFileAsync(ct)),
                new("清理系统缓存",
                    "将执行以下操作：\n\n• 停止 BITS 后台智能传输服务\n• 停止 Windows Update 服务\n• 清理 SoftwareDistribution\\Download 缓存\n• 重新启动相关服务\n\n如果正在下载更新，可能会导致更新失败。\n\n确定要执行吗？",
                    "Windows更新缓存清理完成！",
                    ct => _optimizationService.CleanWindowsUpdateCacheAsync(ct)),
                new("清理DNS缓存",
                    "将刷新DNS解析缓存。\n\n这可以解决部分网络连接问题。\n\n确定要执行吗？",
                    "DNS缓存已清理！",
                    ct => _optimizationService.FlushDnsAsync(ct)),
                new("清理缩略图缓存",
                    "将清理Windows缩略图缓存文件。\n\n缓存会在下次浏览图片时自动重建。\n\n确定要执行吗？",
                    "缩略图缓存清理完成！",
                    ct => _optimizationService.CleanThumbnailCacheAsync(ct)),
                new("重启资源管理器",
                    "将重启Windows资源管理器进程。\n\n• 桌面临时会闪烁一下\n• 任务栏和桌面图标会重新加载\n• 未保存的文件夹窗口状态可能丢失\n\n确定要执行吗？",
                    "",
                    ct => _optimizationService.RestartExplorerAsync(ct)),
                new("清理更新残留",
                    "将清理以下位置的更新残留文件：\n\n• SoftwareDistribution\\Download\n• WinSxS\\Backup\n• Windows\\Temp\n\n此操作会停止相关服务，完成后自动恢复。\n\n确定要执行吗？",
                    "更新残留文件清理完成！",
                    ct => _optimizationService.CleanUpdateResidueAsync(ct)),
                new("LSP修复/网络重置",
                    "将执行以下网络重置操作：\n\n• 重置 Winsock 目录\n• 重置 IP 协议栈\n• 刷新 DNS 缓存\n\n此操作可以解决部分网络连接问题。\n建议在操作完成后重启计算机。\n\n确定要执行吗？",
                    "网络重置完成！\n\n建议重启计算机以使更改生效。",
                    ct => _optimizationService.ResetLspAsync(ct))
            };

            _toggleActions = new List<ToggleAction>
            {
                new("Windows自动更新",
                    "确定要{0}Windows自动更新吗？",
                    "Windows自动更新已{0}！",
                    async (idx, ct) => { if (idx == 0) await _optimizationService.DisableAutoUpdateAsync(ct); else await _optimizationService.EnableAutoUpdateAsync(ct); },
                    () => _optimizationService.IsAutoUpdateEnabledAsync(),
                    ""),
                new("系统休眠",
                    "确定要{0}系统休眠吗？\n\n{1}",
                    "系统休眠已{0}！",
                    async (idx, ct) => { if (idx == 0) await _optimizationService.DisableHibernateAsync(ct); else await _optimizationService.EnableHibernateAsync(ct); },
                    () => _optimizationService.IsHibernateEnabledAsync(),
                    ""),
                new("用户账户控制",
                    "确定要{0}用户账户控制(UAC)吗？\n\n{1}",
                    "用户账户控制已{0}！\n\n可能需要重启系统才能生效。",
                    async (idx, ct) => { if (idx == 0) await _optimizationService.DisableUacAsync(ct); else await _optimizationService.EnableUacAsync(ct); },
                    () => _optimizationService.IsUacEnabledAsync(),
                    "⚠️ 关闭UAC会降低系统安全性，可能导致恶意软件更容易运行。")
            };

            CleanTempCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[0]));
            ResetHostsCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[1]));
            CleanWindowsUpdateCacheCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[2]));
            FlushDnsCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[3]));
            CleanThumbnailCacheCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[4]));
            RestartExplorerCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[5]));
            CleanUpdateResidueCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[6]));
            ResetLspCommand = new AsyncRelayCommand(() => ExecuteOptimizationAsync(_optimizationActions[7]));
            LaunchEasySettingsCommand = new RelayCommand(LaunchEasySettings);

            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _refreshTimer.Tick += RefreshTimer_Tick;

            _ = InitializeCurrentSettingsAsync();
        }

        public override void Dispose()
        {
            _operationCts?.Cancel();
            _operationCts?.Dispose();
            _operationCts = null;

            if (_refreshTimer != null)
            {
                _refreshTimer.Stop();
                _refreshTimer.Tick -= RefreshTimer_Tick;
            }
            base.Dispose();
        }

        private void LaunchEasySettings()
        {
            try
            {
                var exePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    AppConstants.Paths.DataDir, AppConstants.Paths.FilesDir,
                    "Windows11轻松设置", "Windows11轻松设置.exe");

                if (!File.Exists(exePath))
                {
                    _dialogService.ShowError($"未找到轻松设置程序:\n{exePath}", "轻松设置");
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(exePath)
                });
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"启动轻松设置失败:\n{ex.Message}", "轻松设置");
            }
        }

        public override void OnActivated()
        {
            _ = RefreshSystemStatusAsync();
            _refreshTimer?.Start();
        }

        public override void OnDeactivated()
        {
            _refreshTimer?.Stop();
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
            SetProperty(ref _selectedPowerPlanIndex, currentPlan switch
            {
                "Ultimate Performance" => 0,
                "High Performance" => 1,
                "Power Saver" => 3,
                _ => 2
            }, nameof(SelectedPowerPlanIndex));

            SetProperty(ref _selectedAutoUpdateIndex, await _optimizationService.IsAutoUpdateEnabledAsync() ? 1 : 0, nameof(SelectedAutoUpdateIndex));
            SetProperty(ref _selectedHibernateIndex, await _optimizationService.IsHibernateEnabledAsync() ? 1 : 0, nameof(SelectedHibernateIndex));
            SetProperty(ref _selectedUacIndex, await _optimizationService.IsUacEnabledAsync() ? 1 : 0, nameof(SelectedUacIndex));

            _isRefreshing = false;
            _isInitialized = true;
        }

        private async Task RefreshSystemStatusAsync()
        {
            _isRefreshing = true;

            var currentPlan = await _optimizationService.GetCurrentPowerPlanAsync();
            var newPowerIndex = currentPlan switch
            {
                "Ultimate Performance" => 0,
                "High Performance" => 1,
                "Power Saver" => 3,
                _ => 2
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

        private async Task ExecuteOptimizationAsync(OptimizationAction action)
        {
            if (!_dialogService.ShowConfirm(action.ConfirmMessage, action.Name)) return;

            try
            {
                IsOperating = true;
                _operationCts?.Cancel();
                _operationCts?.Dispose();
                _operationCts = new CancellationTokenSource();
                var ct = _operationCts.Token;

                await action.ExecuteAsync(ct);
                if (!string.IsNullOrEmpty(action.SuccessMessage))
                {
                    _dialogService.ShowInfo(action.SuccessMessage, "完成");
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                HandleException(ex);
            }
            finally
            {
                IsOperating = false;
                _operationCts?.Dispose();
                _operationCts = null;
                await RefreshSystemStatusAsync();
            }
        }

        private async Task ExecuteToggleAsync(ToggleAction action, int index)
        {
            var status = index == 1 ? "开启" : "关闭";
            var warning = action.WarningMessage;
            var extraInfo = index == 0 && !string.IsNullOrEmpty(warning) ? warning : "";
            var confirmMessage = string.Format(action.ConfirmTemplate, status, extraInfo);

            if (!_dialogService.ShowConfirm(confirmMessage, $"{action.Name}设置"))
            {
                await RefreshSystemStatusAsync();
                return;
            }

            try
            {
                _operationCts?.Cancel();
                _operationCts?.Dispose();
                _operationCts = new CancellationTokenSource();
                var ct = _operationCts.Token;

                await action.ExecuteAsync(index, ct);
                _dialogService.ShowInfo(string.Format(action.SuccessTemplate, status), "完成");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                HandleException(ex);
            }
            finally
            {
                _operationCts?.Dispose();
                _operationCts = null;
                await RefreshSystemStatusAsync();
            }
        }

        private async Task SetPowerPlanAsync(int index)
        {
            var planName = index switch
            {
                0 => "卓越性能",
                1 => "高性能",
                2 => "平衡",
                3 => "节能",
                _ => "平衡"
            };

            var isWin11 = IsWindows11();

            if (isWin11)
            {
                var win11Message = $"确定要将电源计划切换为【{planName}】吗？\n\n" +
                                   "⚠️ 检测到当前系统为 Windows 11\n\n" +
                                   "Windows 11 的电源管理已优先使用「设置 > 系统 > 电源和电池 > 电源模式」，" +
                                   "通过控制面板修改电源计划可能会覆盖设置中的电源模式，导致其失效。\n\n" +
                                   "建议优先在「Windows 设置 > 系统 > 电源和电池」中调整电源模式。\n\n" +
                                   "是否仍要继续？";
                if (!_dialogService.ShowConfirm(win11Message, "切换电源计划"))
                {
                    await RefreshSystemStatusAsync();
                    return;
                }
            }
            else
            {
                if (!_dialogService.ShowConfirm($"确定要将电源计划切换为【{planName}】吗？", "切换电源计划"))
                {
                    await RefreshSystemStatusAsync();
                    return;
                }
            }

            var actualPlanName = index switch
            {
                0 => "Ultimate Performance",
                1 => "High Performance",
                2 => "Balanced",
                3 => "Power Saver",
                _ => "Balanced"
            };

            try
            {
                _operationCts?.Cancel();
                _operationCts?.Dispose();
                _operationCts = new CancellationTokenSource();
                var ct = _operationCts.Token;

                await _optimizationService.SetPowerPlanAsync(actualPlanName, ct);
                _dialogService.ShowInfo($"电源计划已切换为【{planName}】！", "完成");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                HandleException(ex);
            }
            finally
            {
                _operationCts?.Dispose();
                _operationCts = null;
                await RefreshSystemStatusAsync();
            }
        }

        private static bool IsWindows11()
        {
            try
            {
                var build = Microsoft.Win32.Registry.GetValue(
                    AppConstants.Registry.WindowsNtCurrentVersion,
                    "CurrentBuild", null)?.ToString();
                if (!string.IsNullOrEmpty(build) && int.TryParse(build, out var buildNumber) && buildNumber >= 22000)
                {
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class DeploymentProgressViewModel : ViewModelBase
    {
        private readonly IInstallExecutor _executor;
        private readonly IDialogService _dialogService;
        private readonly DeploymentPlan _plan;
        private readonly Dictionary<string, string> _userSelections;
        private readonly CancellationTokenSource _cts;
        private readonly object _logLock = new();
        private DeploymentResult? _result;
        private bool _isCompleted;
        private bool _isCancelling;
        private bool _isCancelled;
        private string _currentTask = "准备中...";
        private string _subtitle = "正在执行部署...";
        private double _progressValue;
        private string _progressText = "0%";
        private string _statusText = "";
        private bool _isCancelButtonVisible = true;
        private bool _isConfirmButtonVisible;
        private string _cancelButtonText = "取消";

        public ObservableCollection<string> Logs { get; } = new();

        public string PlanName => _plan.Name;
        public string CurrentTask { get => _currentTask; set => SetProperty(ref _currentTask, value); }
        public string Subtitle { get => _subtitle; set => SetProperty(ref _subtitle, value); }
        public double ProgressValue { get => _progressValue; set => SetProperty(ref _progressValue, value); }
        public string ProgressText { get => _progressText; set => SetProperty(ref _progressText, value); }
        public string StatusMessage { get => _statusText; set => SetProperty(ref _statusText, value); }
        public bool IsCompleted => _isCompleted;
        public bool IsCancelButtonVisible { get => _isCancelButtonVisible; set => SetProperty(ref _isCancelButtonVisible, value); }
        public bool IsConfirmButtonVisible { get => _isConfirmButtonVisible; set => SetProperty(ref _isConfirmButtonVisible, value); }
        public string CancelButtonText { get => _cancelButtonText; set => SetProperty(ref _cancelButtonText, value); }

        public ICommand CancelCommand { get; }

        private bool _disposed;

        public DeploymentProgressViewModel(
            IInstallExecutor executor,
            IDialogService dialogService,
            DeploymentPlan plan,
            Dictionary<string, string> userSelections)
        {
            _executor = executor;
            _dialogService = dialogService;
            _plan = plan;
            _userSelections = userSelections;
            _cts = new CancellationTokenSource();

            CancelCommand = new RelayCommand(_ => CancelDeployment());

            BindingOperations.EnableCollectionSynchronization(Logs, _logLock);

            _executor.ProgressChanged += Executor_ProgressChanged;
            _executor.InstallCompleted += Executor_InstallCompleted;
            _executor.LogMessage += Executor_LogMessage;
        }

        public async Task ExecuteDeploymentAsync()
        {
            try
            {
                CurrentTask = "开始部署...";
                Subtitle = "正在执行部署任务";

                _result = await _executor.ExecuteDeploymentAsync(_plan, _userSelections, _cts.Token);
                OnDeploymentCompleted();
            }
            catch (OperationCanceledException)
            {
                AddLog("部署已取消");
                _result ??= new DeploymentResult { PlanName = _plan.Name, StartTime = DateTime.Now, EndTime = DateTime.Now };
                OnDeploymentCompleted();
            }
            catch (Exception ex)
            {
                AddLog($"部署出错: {ex.Message}");
                _result ??= new DeploymentResult { PlanName = _plan.Name, StartTime = DateTime.Now, EndTime = DateTime.Now };
                OnDeploymentCompleted();
            }
        }

        private void OnDeploymentCompleted()
        {
            _isCompleted = true;
            OnPropertyChanged(nameof(IsCompleted));
            IsCancelButtonVisible = false;
            IsConfirmButtonVisible = true;

            if (_isCancelled)
            {
                Subtitle = "部署已取消";
                AddLog("");
                AddLog("========== 部署取消 ==========");
                AddLog("取消原因: 用户主动取消部署");
                AddLog("说明: 当前正在执行的操作已完成，后续操作已跳过");
                AddLog("================================");
            }

            if (_result != null)
            {
                var summary = _result.GetSummary();

                if (!_isCancelled)
                {
                    Subtitle = $"完成 - 成功: {summary.SuccessCount}, 失败: {summary.FailedCount}, 跳过: {summary.SkippedCount}";
                }
                else
                {
                    var cancelledCount = _result.Results.Count(r => r.Status == InstallStatus.Cancelled);
                    Subtitle = $"已取消 - 成功: {summary.SuccessCount}, 失败: {summary.FailedCount}, 取消: {cancelledCount}";
                }

                StatusMessage = $"总耗时: {summary.TotalDuration:hh\\:mm\\:ss}";

                if (summary.RequiresRestart)
                {
                    AddLog("");
                    AddLog("注意: 部分软件安装后需要重启计算机");
                }

                if (summary.FailedItems.Any())
                {
                    AddLog("");
                    AddLog("--- 失败项目 ---");
                    foreach (var item in summary.FailedItems)
                    {
                        AddLog(item);
                    }
                }

                if (_isCancelled)
                {
                    var cancelledItems = _result.Results.Where(r => r.Status == InstallStatus.Cancelled).ToList();
                    if (cancelledItems.Any())
                    {
                        AddLog("");
                        AddLog("--- 已取消项目 ---");
                        foreach (var item in cancelledItems)
                        {
                            AddLog($"○ {item.SoftwareName}: 用户取消部署，未执行");
                        }
                    }
                }

                if (summary.ArchivesRequiringManualAction.Any())
                {
                    AddLog("");
                    AddLog("--- 需手动解压运行的压缩包 ---");
                    foreach (var archive in summary.ArchivesRequiringManualAction)
                    {
                        AddLog($"[{archive.ArchiveType}] {archive.FileName} - {archive.Name}");
                    }
                }
            }
        }

        private void Executor_ProgressChanged(object? sender, InstallProgress e)
        {
            if (_isCancelling)
            {
                CurrentTask = $"等待当前操作完成... ({e.CurrentSoftware})";
                Subtitle = $"正在取消 - 等待 [{e.CurrentIndex}/{e.TotalCount}] {e.CurrentSoftware} 完成";
            }
            else
            {
                CurrentTask = e.StatusMessage;
                ProgressValue = e.ProgressPercent;
                ProgressText = $"{e.ProgressPercent:F0}%";
                Subtitle = $"[{e.CurrentIndex}/{e.TotalCount}] {e.CurrentSoftware}";
            }
        }

        private void Executor_InstallCompleted(object? sender, InstallResult e)
        {
            var icon = e.Status switch
            {
                InstallStatus.Success => "✓",
                InstallStatus.Failed => "✗",
                InstallStatus.Skipped => "○",
                InstallStatus.ManualRequired => "!",
                InstallStatus.Cancelled => "○",
                _ => "?"
            };

            AddLog($"{icon} {e.SoftwareName}: {e.Message}");

            if (_isCancelling && e.Status != InstallStatus.Cancelled)
            {
                AddLog($"  → 当前操作已完成，后续操作将跳过");
            }
        }

        private void Executor_LogMessage(object? sender, string e)
        {
            AddLog(e);
        }

        public void AddLog(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            Logs.Add($"[{timestamp}] {message}");

            if (Logs.Count > 500)
            {
                var keepItems = Logs.Skip(Logs.Count - 400).ToList();
                Logs.Clear();
                foreach (var item in keepItems)
                {
                    Logs.Add(item);
                }
            }
        }

        private void CancelDeployment()
        {
            if (_isCompleted)
            {
                return;
            }

            if (_isCancelling)
            {
                return;
            }

            if (_dialogService.ShowConfirm(
                "确定要取消部署吗？\n\n当前正在执行的操作会完成后再停止，后续操作将被跳过。",
                "确认取消"))
            {
                _isCancelling = true;
                _isCancelled = true;
                CancelButtonText = "取消中...";
                IsCancelButtonVisible = false;
                Subtitle = "正在取消 - 等待当前操作完成...";
                CurrentTask = "等待当前操作完成...";
                AddLog("");
                AddLog(">>> 用户请求取消部署");
                AddLog(">>> 等待当前操作完成后停止...");

                _cts.Cancel();
                _executor.Cancel();
            }
        }

        public override void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _executor.ProgressChanged -= Executor_ProgressChanged;
            _executor.InstallCompleted -= Executor_InstallCompleted;
            _executor.LogMessage -= Executor_LogMessage;
            _cts.Dispose();
            base.Dispose();
        }
    }
}

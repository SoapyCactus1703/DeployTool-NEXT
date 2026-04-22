using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using SmartDeployTool.Controls;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class DeploymentProgressWindow : Window
    {
        private readonly IInstallExecutor _executor;
        private readonly DeploymentPlan _plan;
        private readonly Dictionary<string, string> _userSelections;
        private readonly CancellationTokenSource _cts;
        private readonly ObservableCollection<string> _logs;
        private DeploymentResult? _result;
        private bool _isCompleted;

        public DeploymentProgressWindow(IInstallExecutor executor, DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            InitializeComponent();
            _executor = executor;
            _plan = plan;
            _userSelections = userSelections;
            _cts = new CancellationTokenSource();
            _logs = new ObservableCollection<string>();

            LogItemsControl.ItemsSource = _logs;
            TitleText.Text = $"部署进度 - {plan.Name}";

            _executor.ProgressChanged += Executor_ProgressChanged;
            _executor.InstallCompleted += Executor_InstallCompleted;
            _executor.LogMessage += Executor_LogMessage;

            Loaded += DeploymentProgressWindow_Loaded;
        }

        private async void DeploymentProgressWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ExecuteDeploymentAsync();
            }
            catch (Exception ex)
            {
                AddLog($"部署出错: {ex.Message}");
                OnDeploymentCompleted();
            }
        }

        private async Task ExecuteDeploymentAsync()
        {
            try
            {
                UpdateStatus("开始部署...", "正在执行部署任务");
                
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

        private void UpdateStatus(string title, string subtitle)
        {
            Dispatcher.InvokeAsync(() =>
            {
                CurrentTaskText.Text = title;
                SubtitleText.Text = subtitle;
            });
        }

        private void OnDeploymentCompleted()
        {
            _isCompleted = true;
            Dispatcher.InvokeAsync(() =>
            {
                CancelButton.Visibility = Visibility.Collapsed;
                ConfirmButton.Visibility = Visibility.Visible;

                if (_result != null)
                {
                    var summary = _result.GetSummary();
                    SubtitleText.Text = $"完成 - 成功: {summary.SuccessCount}, 失败: {summary.FailedCount}, 跳过: {summary.SkippedCount}";
                    StatusText.Text = $"总耗时: {summary.TotalDuration:hh\\:mm\\:ss}";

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
            });
        }

        private void Executor_ProgressChanged(object? sender, InstallProgress e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                CurrentTaskText.Text = e.StatusMessage;
                ProgressBar.Value = e.ProgressPercent;
                ProgressText.Text = $"{e.ProgressPercent:F0}%";
                SubtitleText.Text = $"[{e.CurrentIndex}/{e.TotalCount}] {e.CurrentSoftware}";
            });
        }

        private void Executor_InstallCompleted(object? sender, InstallResult e)
        {
            var icon = e.Status switch
            {
                InstallStatus.Success => "✓",
                InstallStatus.Failed => "✗",
                InstallStatus.Skipped => "○",
                InstallStatus.ManualRequired => "!",
                _ => "?"
            };

            AddLog($"{icon} {e.SoftwareName}: {e.Message}");
        }

        private void Executor_LogMessage(object? sender, string e)
        {
            AddLog(e);
        }

        private void AddLog(string message)
        {
            Dispatcher.InvokeAsync(() =>
            {
                var timestamp = DateTime.Now.ToString("HH:mm:ss");
                _logs.Add($"[{timestamp}] {message}");

                while (_logs.Count > 500)
                {
                    _logs.RemoveAt(0);
                }

                LogScrollViewer.ScrollToEnd();
            });
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isCompleted)
            {
                if (CustomDialogWindow.ShowConfirm("确定要取消部署吗？", "确认取消"))
                {
                    _cts.Cancel();
                    _executor.Cancel();
                }
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _executor.ProgressChanged -= Executor_ProgressChanged;
            _executor.InstallCompleted -= Executor_InstallCompleted;
            _executor.LogMessage -= Executor_LogMessage;
            _cts.Dispose();
            base.OnClosed(e);
        }
    }
}

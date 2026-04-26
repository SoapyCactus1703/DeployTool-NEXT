using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class UpdateViewModel : ViewModelBase
    {
        private readonly IUpdateService _updateService;
        private readonly ILogService _logService;
        private readonly IDialogService _dialogService;
        private readonly IDispatcherService _dispatcherService;
        private CancellationTokenSource? _cts;

        public enum UpdateStatusType { Checking, UpToDate, UpdateAvailable, Downloading, ReadyToInstall, Error }

        public string CurrentVersionText => AppVersion.FullVersion;
        public string AuthorText => AppVersion.Author;

        private string _statusText = "正在检查...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private UpdateStatusType _statusType = UpdateStatusType.Checking;
        public UpdateStatusType StatusType
        {
            get => _statusType;
            set => SetProperty(ref _statusType, value);
        }

        private string _releaseNotes = "正在获取更新信息...";
        public string ReleaseNotes
        {
            get => _releaseNotes;
            set => SetProperty(ref _releaseNotes, value);
        }

        private bool _isCheckButtonEnabled = false;
        public bool IsCheckButtonEnabled
        {
            get => _isCheckButtonEnabled;
            set => SetProperty(ref _isCheckButtonEnabled, value);
        }

        private bool _isUpdateButtonVisible;
        public bool IsUpdateButtonVisible
        {
            get => _isUpdateButtonVisible;
            set => SetProperty(ref _isUpdateButtonVisible, value);
        }

        private bool _isUpdateButtonEnabled = true;
        public bool IsUpdateButtonEnabled
        {
            get => _isUpdateButtonEnabled;
            set => SetProperty(ref _isUpdateButtonEnabled, value);
        }

        private string _updateButtonText = "立即更新";
        public string UpdateButtonText
        {
            get => _updateButtonText;
            set => SetProperty(ref _updateButtonText, value);
        }

        private double _downloadProgress;
        public double DownloadProgress
        {
            get => _downloadProgress;
            set => SetProperty(ref _downloadProgress, value);
        }

        private bool _isDownloading;
        public bool IsDownloading
        {
            get => _isDownloading;
            set => SetProperty(ref _isDownloading, value);
        }

        private UpdateInfo? _updateInfo;
        private string? _downloadPath;

        public ICommand CheckUpdateCommand { get; }
        public ICommand UpdateCommand { get; }
        public ICommand OpenReleasePageCommand { get; }

        public UpdateViewModel(IUpdateService updateService, ILogService logService, IDialogService dialogService, IDispatcherService dispatcherService)
        {
            _updateService = updateService;
            _logService = logService;
            _dialogService = dialogService;
            _dispatcherService = dispatcherService;

            _updateService.DownloadProgressChanged += OnDownloadProgress;
            _updateService.UpdateError += OnUpdateError;

            CheckUpdateCommand = new AsyncRelayCommand(CheckUpdateAsync, () => IsCheckButtonEnabled);
            UpdateCommand = new AsyncRelayCommand(DownloadAndInstallAsync, () => IsUpdateButtonEnabled);
            OpenReleasePageCommand = new RelayCommand(_ => _updateService.OpenReleasePage());
        }

        public async Task CheckUpdateAsync()
        {
            try
            {
                IsCheckButtonEnabled = false;
                StatusText = "正在检查...";
                StatusType = UpdateStatusType.Checking;
                ReleaseNotes = "正在获取更新信息...";

                var updateInfo = await _updateService.CheckForUpdateAsync();

                if (updateInfo == null)
                {
                    ShowError("无法获取发布信息");
                    return;
                }

                _updateInfo = updateInfo;

                var notes = $"版本：v{updateInfo.Version}";
                if (updateInfo.ReleaseDate.HasValue)
                    notes += $" ({updateInfo.ReleaseDate.Value:yyyy-MM-dd})";
                notes += $"\n\n{updateInfo.ReleaseNotes}";
                ReleaseNotes = notes;

                if (!string.IsNullOrEmpty(updateInfo.DownloadUrl))
                {
                    StatusType = UpdateStatusType.UpdateAvailable;
                    StatusText = $"发现新版本 v{updateInfo.Version}";
                    IsUpdateButtonVisible = true;
                }
                else
                {
                    StatusType = UpdateStatusType.UpToDate;
                    StatusText = "当前已是最新版本";
                    IsUpdateButtonVisible = false;
                }

                IsCheckButtonEnabled = true;
            }
            catch (Exception ex)
            {
                ShowError($"检查失败: {ex.Message}");
                _logService.LogError($"检查更新失败: {ex}");
            }
        }

        private async Task DownloadAndInstallAsync()
        {
            if (_updateInfo == null || string.IsNullOrEmpty(_updateInfo.DownloadUrl))
            {
                _dialogService.ShowError("下载地址无效", "错误");
                return;
            }

            IsUpdateButtonEnabled = false;
            UpdateButtonText = "下载中...";
            IsDownloading = true;
            StatusType = UpdateStatusType.Downloading;

            try
            {
                var extension = _updateInfo.DownloadUrl.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? ".exe" : ".zip";
                var temp = Path.Combine(Path.GetTempPath(), $"{AppVersion.Description}_v{_updateInfo.Version}{extension}");
                _downloadPath = temp;

                _cts = new CancellationTokenSource();
                var success = await _updateService.DownloadUpdateAsync(_updateInfo.DownloadUrl, temp, _updateInfo.Sha256, _cts.Token);

                if (success)
                {
                    var result = _dialogService.ShowConfirm(
                        "下载完成，是否立即安装？\n程序将关闭并自动重启。",
                        "安装更新");

                    if (result)
                    {
                        _updateService.InstallUpdate(temp);
                    }
                    else
                    {
                        IsUpdateButtonEnabled = true;
                        UpdateButtonText = "立即更新";
                    }
                }
                else
                {
                    IsUpdateButtonEnabled = true;
                    UpdateButtonText = "立即更新";
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"下载失败: {ex.Message}", "错误");
                IsUpdateButtonEnabled = true;
                UpdateButtonText = "立即更新";
            }
            finally
            {
                IsDownloading = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        private void OnDownloadProgress(object? sender, DownloadProgressEventArgs e)
        {
            _dispatcherService.BeginInvoke(() =>
            {
                DownloadProgress = e.ProgressPercentage;
            });
        }

        private void OnUpdateError(object? sender, string error)
        {
            ShowError(error);
        }

        private void ShowError(string msg)
        {
            StatusType = UpdateStatusType.Error;
            StatusText = msg;
            ReleaseNotes = msg;
            IsCheckButtonEnabled = true;
        }

        public void CancelDownload()
        {
            _cts?.Cancel();
        }

        public override void Dispose()
        {
            _cts?.Dispose();
            _updateService.DownloadProgressChanged -= OnDownloadProgress;
            _updateService.UpdateError -= OnUpdateError;
            base.Dispose();
        }
    }
}

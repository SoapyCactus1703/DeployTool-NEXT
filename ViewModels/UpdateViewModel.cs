using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class UpdateViewModel : ViewModelBase
    {
        private readonly IUpdateService _updateService;
        private readonly ILogService _logService;
        private readonly IDialogService _dialogService;
        private CancellationTokenSource? _cts;

        private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static readonly SolidColorBrush BlueBrush = CreateFrozenBrush(59, 130, 246);
        private static readonly SolidColorBrush RedBrush = CreateFrozenBrush(239, 68, 68);
        private static readonly SolidColorBrush GreenBrush = CreateFrozenBrush(16, 185, 129);

        public string CurrentVersionText => AppVersion.FullVersion;
        public string AuthorText => AppVersion.Author;

        private string _statusText = "正在检查...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private Brush _statusDotFill = BlueBrush;
        public Brush StatusDotFill
        {
            get => _statusDotFill;
            set => SetProperty(ref _statusDotFill, value);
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

        public UpdateViewModel(IUpdateService updateService, ILogService logService, IDialogService dialogService)
        {
            _updateService = updateService;
            _logService = logService;
            _dialogService = dialogService;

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
                StatusDotFill = BlueBrush;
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
                    StatusDotFill = RedBrush;
                    StatusText = $"发现新版本 v{updateInfo.Version}";
                    IsUpdateButtonVisible = true;
                }
                else
                {
                    StatusDotFill = GreenBrush;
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

            try
            {
                var extension = _updateInfo.DownloadUrl.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? ".exe" : ".zip";
                var temp = Path.Combine(Path.GetTempPath(), $"XilinMinGaoSystemToolbox_v{_updateInfo.Version}{extension}");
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
            Application.Current?.Dispatcher.InvokeAsync(() =>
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
            StatusDotFill = RedBrush;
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

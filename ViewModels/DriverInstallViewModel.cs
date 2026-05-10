using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class DriverInstallViewModel : ViewModelBase
    {
        private readonly ISdioService _sdioService;
        private readonly IDialogService _dialogService;
        private readonly IServerConnectionService _connectionService;
        private readonly IDispatcherService _dispatcherService;
        private CancellationTokenSource? _cts;
        private bool _isInitialized;

        public bool IsServerConnected => _connectionService.IsConnected;
        public string ConnectionStatus => _connectionService.StatusText;
        public string ConnectionStatusColor => _connectionService.StatusColor;
        public bool IsOffline => !IsServerConnected;
        public bool Is360DriverAvailable => _sdioService.Is360DriverAvailable;

        private string _sdioStatusText = "SDIO 未加载";
        public string SdioStatusText
        {
            get => _sdioStatusText;
            set => SetProperty(ref _sdioStatusText, value);
        }

        private string _statusText = "准备就绪";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _showProgress;
        public bool ShowProgress
        {
            get => _showProgress;
            set
            {
                if (SetProperty(ref _showProgress, value))
                {
                    OnPropertyChanged(nameof(ShowInstallProgress));
                    OnPropertyChanged(nameof(ShowCancelButton));
                }
            }
        }

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set
            {
                if (SetProperty(ref _isScanning, value))
                {
                    OnPropertyChanged(nameof(ShowInstallProgress));
                    OnPropertyChanged(nameof(ShowCancelButton));
                }
            }
        }

        public bool ShowInstallProgress => ShowProgress && !IsScanning;
        public bool ShowCancelButton => ShowProgress;

        private bool _isDeterministicProgress;
        public bool IsDeterministicProgress
        {
            get => _isDeterministicProgress;
            set => SetProperty(ref _isDeterministicProgress, value);
        }

        private double _installProgress;
        public double InstallProgress
        {
            get => _installProgress;
            set => SetProperty(ref _installProgress, value);
        }

        private string _installProgressText = "";
        public string InstallProgressText
        {
            get => _installProgressText;
            set => SetProperty(ref _installProgressText, value);
        }

        private bool _hasScanned;
        public bool HasScanned
        {
            get => _hasScanned;
            set => SetProperty(ref _hasScanned, value);
        }

        private int _notInstalledCount;
        public int NotInstalledCount
        {
            get => _notInstalledCount;
            set => SetProperty(ref _notInstalledCount, value);
        }

        private int _betterMatchCount;
        public int BetterMatchCount
        {
            get => _betterMatchCount;
            set => SetProperty(ref _betterMatchCount, value);
        }

        private int _okCount;
        public int OkCount
        {
            get => _okCount;
            set => SetProperty(ref _okCount, value);
        }

        private bool _selectAll = true;
        public bool SelectAll
        {
            get => _selectAll;
            set
            {
                if (SetProperty(ref _selectAll, value))
                {
                    foreach (var device in Devices)
                    {
                        if (device.CanInstall)
                        {
                            device.IsSelected = value;
                        }
                    }
                    UpdateSelectedCount();
                }
            }
        }

        private int _selectedInstallCount;
        public int SelectedInstallCount
        {
            get => _selectedInstallCount;
            set => SetProperty(ref _selectedInstallCount, value);
        }

        private bool _hasInstallableDrivers;
        public bool HasInstallableDrivers
        {
            get => _hasInstallableDrivers;
            set => SetProperty(ref _hasInstallableDrivers, value);
        }

        private bool _hasSelectedInstallableDrivers;
        public bool HasSelectedInstallableDrivers
        {
            get => _hasSelectedInstallableDrivers;
            set => SetProperty(ref _hasSelectedInstallableDrivers, value);
        }

        public ObservableCollection<SdioDeviceInfo> Devices { get; }

        public ICommand ScanCommand { get; }
        public ICommand InstallAllCommand { get; }
        public ICommand InstallSelectedCommand { get; }
        public ICommand InstallSingleCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand RefreshConnectionCommand { get; }
        public ICommand Launch360DriverCommand { get; }

        public DriverInstallViewModel(
            ISdioService sdioService,
            IDialogService dialogService,
            IServerConnectionService connectionService,
            IDispatcherService dispatcherService)
        {
            _sdioService = sdioService;
            _dialogService = dialogService;
            _connectionService = connectionService;
            _dispatcherService = dispatcherService;

            Devices = new ObservableCollection<SdioDeviceInfo>();
            _isInitialized = false;

            _connectionService.ConnectionStateChanged += OnConnectionStateChanged;
            _sdioService.PathRefreshed += OnSdioPathRefreshed;

            ScanCommand = new AsyncRelayCommand(ScanAsync, () => !ShowProgress && _sdioService.IsSdioAvailable);
            InstallAllCommand = new AsyncRelayCommand(InstallAllAsync, () => HasInstallableDrivers && !ShowProgress);
            InstallSelectedCommand = new AsyncRelayCommand(InstallSelectedAsync, () => HasSelectedInstallableDrivers && !ShowProgress);
            InstallSingleCommand = new AsyncRelayCommand<SdioDeviceInfo>(InstallSingleAsync, d => d != null && d.CanInstall && !ShowProgress);
            CancelCommand = new RelayCommand(_ => Cancel(), _ => ShowProgress);
            RefreshConnectionCommand = new AsyncRelayCommand(RefreshConnectionStatusAsync);
            Launch360DriverCommand = new RelayCommand(_ => Launch360Driver(), _ => Is360DriverAvailable);

            UpdateSdioStatus();
        }

        public override void Dispose()
        {
            _connectionService.ConnectionStateChanged -= OnConnectionStateChanged;
            _sdioService.PathRefreshed -= OnSdioPathRefreshed;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            base.Dispose();
        }

        private void UpdateSdioStatus()
        {
            if (_sdioService.IsSdioAvailable)
            {
                SdioStatusText = "SDIO 就绪";
            }
            else
            {
                SdioStatusText = "SDIO 未找到";
            }
        }

        private void OnSdioPathRefreshed(object? sender, EventArgs e)
        {
            _dispatcherService.BeginInvoke(UpdateSdioStatus);
        }

        private void OnConnectionStateChanged(object? sender, EventArgs e)
        {
            _dispatcherService.BeginInvoke(() =>
            {
                OnPropertyChanged(nameof(IsServerConnected));
                OnPropertyChanged(nameof(ConnectionStatus));
                OnPropertyChanged(nameof(ConnectionStatusColor));
                OnPropertyChanged(nameof(IsOffline));
                OnPropertyChanged(nameof(Is360DriverAvailable));
                CommandManager.InvalidateRequerySuggested();
            });
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            await RefreshConnectionStatusAsync();
        }

        private async Task RefreshConnectionStatusAsync()
        {
            await _connectionService.RefreshAsync();
            _sdioService.RefreshPath();
        }

        private async Task ScanAsync()
        {
            ShowProgress = true;
            IsScanning = true;
            IsDeterministicProgress = false;
            StatusText = "正在扫描设备...";
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            EventHandler<string> scanOutputHandler = OnSdioOutput;
            _sdioService.OutputReceived += scanOutputHandler;

            try
            {
                var result = await _sdioService.ScanAsync(_cts.Token);

                await _dispatcherService.InvokeAsync(() =>
                {
                    Devices.Clear();
                    foreach (var device in result.Devices)
                    {
                        Devices.Add(device);
                    }

                    NotInstalledCount = result.NotInstalledCount;
                    BetterMatchCount = result.BetterMatchCount;
                    OkCount = result.OkCount;
                    HasScanned = true;
                    HasInstallableDrivers = result.HasInstallableDrivers;
                    StatusText = $"扫描完成，发现 {result.TotalDevices} 个设备";
                    UpdateSelectedCount();
                });
            }
            catch (OperationCanceledException)
            {
                StatusText = "扫描已取消";
            }
            catch (Exception ex)
            {
                StatusText = $"扫描失败: {ex.Message}";
            }
            finally
            {
                _sdioService.OutputReceived -= scanOutputHandler;
                IsScanning = false;
                ShowProgress = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void OnSdioOutput(object? sender, string output)
        {
            _dispatcherService.BeginInvoke(() =>
            {
                if (output.StartsWith("Args:", StringComparison.OrdinalIgnoreCase) ||
                    output.StartsWith("[ERR]", StringComparison.OrdinalIgnoreCase) ||
                    output.Contains("verbose", StringComparison.OrdinalIgnoreCase) ||
                    output.Trim().Length == 0)
                {
                    return;
                }

                if (output.Contains("scanning", StringComparison.OrdinalIgnoreCase) ||
                    output.Contains("detecting", StringComparison.OrdinalIgnoreCase))
                {
                    StatusText = "正在扫描设备...";
                    return;
                }

                if (output.Contains("installing", StringComparison.OrdinalIgnoreCase))
                {
                    StatusText = "正在安装驱动...";
                    return;
                }

                if (output.Contains("oping", StringComparison.OrdinalIgnoreCase) ||
                    output.Contains("loading", StringComparison.OrdinalIgnoreCase) ||
                    output.Contains("opening", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (output.Contains("Snappy Driver Installer", StringComparison.OrdinalIgnoreCase) ||
                    output.StartsWith("v1.", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (output.Length < 80)
                {
                    StatusText = output;
                }
            });
        }

        private async Task InstallAllAsync()
        {
            if (!HasInstallableDrivers) return;

            ShowProgress = true;
            IsDeterministicProgress = false;
            StatusText = "正在安装全部驱动...";
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            EventHandler<string>? installOutputHandler = OnSdioOutput;
            _sdioService.OutputReceived += installOutputHandler;

            try
            {
                var success = await _sdioService.InstallAllAsync(_cts.Token);

                if (success)
                {
                    StatusText = "安装完成，正在重新扫描设备...";

                    _sdioService.OutputReceived -= installOutputHandler;
                    installOutputHandler = null;

                    await Task.Delay(2000);
                    await ScanAsync();

                    _dialogService.ShowInfo("驱动安装完成，设备列表已刷新。", "安装完成");
                }
                else
                {
                    StatusText = "安装过程中出现错误";

                    _dialogService.ShowWarning("驱动安装过程中出现错误，部分驱动可能未成功安装。", "安装结果");
                }
            }
            catch (OperationCanceledException)
            {
                StatusText = "安装已取消";
            }
            catch (Exception ex)
            {
                StatusText = $"安装失败: {ex.Message}";
            }
            finally
            {
                if (installOutputHandler != null)
                {
                    _sdioService.OutputReceived -= installOutputHandler;
                }
                ShowProgress = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task InstallSelectedAsync()
        {
            var selectedDevices = Devices.Where(d => d.IsSelected && d.CanInstall).ToList();
            if (selectedDevices.Count == 0) return;

            await InstallDevicesOneByOneAsync(selectedDevices);
        }

        private async Task InstallSingleAsync(SdioDeviceInfo? device)
        {
            if (device == null || !device.CanInstall) return;

            await InstallDevicesOneByOneAsync(new[] { device });
        }

        private async Task InstallDevicesOneByOneAsync(System.Collections.Generic.IList<SdioDeviceInfo> devices)
        {
            ShowProgress = true;
            IsDeterministicProgress = true;
            InstallProgress = 0;
            InstallProgressText = $"0/{devices.Count}";
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            var total = devices.Count;
            var completed = 0;
            var successCount = 0;
            var failCount = 0;

            try
            {
                foreach (var device in devices)
                {
                    if (_cts.Token.IsCancellationRequested) break;

                    StatusText = $"正在安装: {device.Name} ({completed + 1}/{total})";
                    InstallProgress = (double)completed / total * 100;
                    InstallProgressText = $"{completed}/{total}";

                    if (device.BetterDriver?.Inf != null && !string.IsNullOrEmpty(device.HwidReg))
                    {
                        try
                        {
                            var success = await _sdioService.InstallDriverAsync(
                                device.HwidReg, device.BetterDriver.Inf, _cts.Token);

                            if (success) successCount++;
                            else failCount++;
                        }
                        catch (OperationCanceledException)
                        {
                            failCount++;
                            break;
                        }
                        catch
                        {
                            failCount++;
                        }
                    }
                    else
                    {
                        failCount++;
                    }

                    completed++;
                }

                InstallProgress = 100;
                InstallProgressText = $"{completed}/{total}";
                StatusText = $"安装完成: {successCount} 成功, {failCount} 失败";

                await Task.Delay(1500);
                await ScanAsync();

                if (failCount == 0)
                {
                    _dialogService.ShowInfo($"驱动安装完成，设备列表已刷新。\n成功: {successCount}", "安装完成");
                }
                else
                {
                    _dialogService.ShowWarning($"驱动安装完成，部分驱动未成功安装。\n成功: {successCount}\n失败: {failCount}", "安装结果");
                }
            }
            catch (OperationCanceledException)
            {
                StatusText = "安装已取消";
            }
            finally
            {
                ShowProgress = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void Cancel()
        {
            _cts?.Cancel();
        }

        private void Launch360Driver()
        {
            if (_sdioService.Launch360DriverMaster())
            {
                StatusText = "已启动360驱动大师（备用方案）";
            }
            else
            {
                StatusText = "启动360驱动大师失败";
            }
        }

        private void UpdateSelectedCount()
        {
            SelectedInstallCount = Devices.Count(d => d.IsSelected && d.CanInstall);
            HasSelectedInstallableDrivers = SelectedInstallCount > 0;
        }
    }
}

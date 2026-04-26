using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IHardwareMonitorService _hardwareMonitor;
        private readonly ISettingsService _settingsService;
        private readonly IPawnIOService _pawnIOService;
        private readonly ILogService _logService;
        private readonly IUpdateService _updateService;
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private readonly ISdioService _sdioService;
        private readonly IThemeService _themeService;
        private readonly IDispatcherService _dispatcherService;
        private System.Timers.Timer? _updateTimer;
        private System.Windows.Threading.DispatcherTimer? _progressAnimationTimer;
        private double _targetProgress;
        private CancellationTokenSource? _initCts;

        private ViewModelBase _currentViewModel;
        private int _selectedNavIndex;
        private bool _isHamburgerMenuOpen;
        private bool _isDarkMode;

        private bool _isInitializing = true;
        private string _initializationStatus = "正在初始化...";
        private double _initializationProgress;
        private bool _showInitializationProgress = true;
        private PawnIOInstallResult? _driverInstallResult = null;

        private const int TotalInitSteps = 6;

        public ViewModelBase CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        public int SelectedNavIndex
        {
            get => _selectedNavIndex;
            set
            {
                if (SetProperty(ref _selectedNavIndex, value))
                {
                    NavigateToPage(value);
                }
            }
        }

        public bool IsHamburgerMenuOpen
        {
            get => _isHamburgerMenuOpen;
            set => SetProperty(ref _isHamburgerMenuOpen, value);
        }

        public bool IsDarkMode
        {
            get => _isDarkMode;
            set => SetProperty(ref _isDarkMode, value);
        }

        public bool IsInitializing
        {
            get => _isInitializing;
            set => SetProperty(ref _isInitializing, value);
        }

        public string InitializationStatus
        {
            get => _initializationStatus;
            set => SetProperty(ref _initializationStatus, value);
        }

        public double InitializationProgress
        {
            get => _initializationProgress;
            set => SetProperty(ref _initializationProgress, value);
        }

        public bool ShowInitializationProgress
        {
            get => _showInitializationProgress;
            set => SetProperty(ref _showInitializationProgress, value);
        }

        public SystemOverviewViewModel SystemOverviewViewModel { get; }
        public DeploymentViewModel DeploymentViewModel { get; }
        public OptimizationViewModel OptimizationViewModel { get; }
        public DriverInstallViewModel DriverInstallViewModel { get; }

        public string AppTitle => AppVersion.Title;

        public ICommand ToggleHamburgerMenuCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenUpdateCommand { get; }
        public ICommand SelectNavCommand { get; }

        public MainViewModel(
            IHardwareMonitorService hardwareMonitor,
            ISettingsService settingsService,
            IPawnIOService pawnIOService,
            ILogService logService,
            IUpdateService updateService,
            IDeploymentConfigService configService,
            IDialogService dialogService,
            ISdioService sdioService,
            IThemeService themeService,
            IDispatcherService dispatcherService,
            SystemOverviewViewModel systemOverviewViewModel,
            DeploymentViewModel deploymentViewModel,
            OptimizationViewModel optimizationViewModel,
            DriverInstallViewModel driverInstallViewModel)
        {
            _hardwareMonitor = hardwareMonitor;
            _settingsService = settingsService;
            _pawnIOService = pawnIOService;
            _logService = logService;
            _updateService = updateService;
            _configService = configService;
            _dialogService = dialogService;
            _sdioService = sdioService;
            _themeService = themeService;
            _dispatcherService = dispatcherService;

            SystemOverviewViewModel = systemOverviewViewModel;
            DeploymentViewModel = deploymentViewModel;
            OptimizationViewModel = optimizationViewModel;
            DriverInstallViewModel = driverInstallViewModel;

            _currentViewModel = SystemOverviewViewModel;
            _selectedNavIndex = 1;
            _isDarkMode = themeService.IsDarkMode;

            ToggleHamburgerMenuCommand = new RelayCommand(_ => IsHamburgerMenuOpen = !IsHamburgerMenuOpen);
            ToggleThemeCommand = new RelayCommand(_ =>
            {
                _themeService.ToggleTheme();
                IsDarkMode = _themeService.IsDarkMode;
            });
            OpenSettingsCommand = new RelayCommand(_ => OpenSettingsWindow());
            OpenUpdateCommand = new RelayCommand(_ => OpenUpdateWindow());
            SelectNavCommand = new RelayCommand(param =>
            {
                if (param is string indexStr && int.TryParse(indexStr, out int index))
                {
                    SelectedNavIndex = index;
                }
            });

            _logService.LogInfo("应用程序启动");
            StartProgressAnimation();
            _initCts = new CancellationTokenSource();
            _ = InitializeAsync(_initCts.Token);
        }

        public override void Dispose()
        {
            _initCts?.Cancel();
            _initCts?.Dispose();
            _initCts = null;

            StopProgressAnimation();
            _updateTimer?.Stop();
            _updateTimer?.Dispose();
            _updateTimer = null;

            SystemOverviewViewModel.Dispose();
            DeploymentViewModel.Dispose();
            OptimizationViewModel.Dispose();
            DriverInstallViewModel.Dispose();

            base.Dispose();
        }

        private async Task InitializeAsync(CancellationToken ct)
        {
            try
            {
                await UpdateProgressAsync("正在初始化...", 0);

                await InitializeConfigAsync(1, ct);
                await InitializePawnIOAsync(2, ct);
                await InitializeHardwareMonitorAsync(3, ct);
                await InitializeSystemOverviewAsync(4, ct);
                await InitializePostSetupAsync(5, ct);
                await FinalizeInitializationAsync(6, ct);

                await UpdateProgressAsync("初始化完成", 100);
                _logService.LogInfo("应用程序初始化完成");

                await Task.Delay(400, ct);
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
                StopProgressAnimation();
                await _dispatcherService.InvokeAsync(() =>
                {
                    IsInitializing = false;
                    ShowDriverInstallWarningIfNeeded();
                });

                _ = SafeInitAsync(DeploymentViewModel.InitializeAsync);
            }
        }

        private void ShowDriverInstallWarningIfNeeded()
        {
            if (_driverInstallResult == null) return;
            var message = _driverInstallResult switch
            {
                PawnIOInstallResult.SetupNotFound => "未找到驱动安装程序，部分硬件控制功能无法使用",
                PawnIOInstallResult.InstallFailed => "驱动安装失败，部分硬件控制功能无法使用",
                _ => "驱动安装异常，部分硬件控制功能无法使用"
            };
            _dialogService.ShowWarning(message, "驱动安装提示");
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

        private async Task InitializeHardwareMonitorAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在初始化硬件监控...", CalcProgress(step));
            _logService.LogInfo("正在初始化硬件监控...");
            await _hardwareMonitor.InitializeAsync();
            _logService.LogInfo("硬件监控初始化完成");

            await UpdateProgressAsync("正在采集硬件数据...", CalcProgress(step) + 5);
            _logService.LogInfo("正在采集硬件数据...");
            await Task.Run(() => _hardwareMonitor.Update());
        }

        private async Task InitializeSystemOverviewAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在加载系统概况...", CalcProgress(step));
            _logService.LogInfo("正在加载系统概况...");

            await _dispatcherService.InvokeAsync(() =>
            {
                SystemOverviewViewModel.InitializeData();
                SystemOverviewViewModel.UpdateData();
            });
        }

        private async Task InitializePostSetupAsync(int step, CancellationToken ct)
        {
            await UpdateProgressAsync("正在完成初始化...", CalcProgress(step));

            if (_updateService.HasOldBackup())
            {
                _updateService.DeleteOldBackup();
            }
        }

        private async Task FinalizeInitializationAsync(int step, CancellationToken ct)
        {
            StartUpdateTimer();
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

        private async Task UpdateProgressAsync(string status, double targetProgress)
        {
            await _dispatcherService.InvokeAsync(() =>
            {
                InitializationStatus = status;
                _targetProgress = targetProgress;
            });
        }

        private void StartProgressAnimation()
        {
            _progressAnimationTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(30)
            };
            _progressAnimationTimer.Tick += OnProgressAnimationTick;
            _progressAnimationTimer.Start();
        }

        private void StopProgressAnimation()
        {
            if (_progressAnimationTimer != null)
            {
                _progressAnimationTimer.Stop();
                _progressAnimationTimer.Tick -= OnProgressAnimationTick;
                _progressAnimationTimer = null;
            }
        }

        private void OnProgressAnimationTick(object? sender, EventArgs e)
        {
            var diff = _targetProgress - _initializationProgress;
            if (Math.Abs(diff) < 0.5)
            {
                if (Math.Abs(InitializationProgress - _targetProgress) > 0.01)
                    InitializationProgress = _targetProgress;
                return;
            }

            var step = Math.Abs(diff) > 5
                ? diff * 0.15 + Math.Sign(diff) * 1.0
                : diff * 0.25;

            var newValue = _initializationProgress + step;

            if (diff > 0 && newValue > _targetProgress)
                newValue = _targetProgress;
            else if (diff < 0 && newValue < _targetProgress)
                newValue = _targetProgress;

            InitializationProgress = newValue;
        }

        private void OpenSettingsWindow()
        {
            IsHamburgerMenuOpen = false;
            _logService.LogInfo("打开设置窗口");
            _dialogService.ShowSettingsWindow();
        }

        private void OpenUpdateWindow()
        {
            IsHamburgerMenuOpen = false;
            _logService.LogInfo("打开更新窗口");
            _dialogService.ShowUpdateWindow();
        }

        private void StartUpdateTimer()
        {
            _updateTimer?.Stop();
            _updateTimer?.Dispose();

            _updateTimer = new System.Timers.Timer(1000);
            _updateTimer.Elapsed += UpdateTimer_Elapsed;
            _updateTimer.AutoReset = true;
            _updateTimer.Start();
        }

        private async void UpdateTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                await UpdateHardwareDataAsync();
                if (_updateTimer != null && _updateTimer.Interval != 1000)
                {
                    _updateTimer.Interval = 1000;
                }
            }
            catch (OperationCanceledException) { _logService?.LogInfo("硬件监控更新已取消"); }
            catch (ObjectDisposedException) { _updateTimer?.Stop(); }
            catch (Exception ex)
            {
                _logService.LogError($"数据更新错误: {ex.Message}");
                if (_updateTimer != null)
                {
                    _updateTimer.Interval = 5000;
                }
            }
        }

        private async Task UpdateHardwareDataAsync()
        {
            await Task.Run(() => _hardwareMonitor.Update()).ConfigureAwait(false);

            await _dispatcherService.InvokeAsync(() =>
            {
                SystemOverviewViewModel.UpdateData();
            });
        }

        private void NavigateToPage(int index)
        {
            var pageName = index switch
            {
                1 => "系统概况",
                2 => "部署工具",
                3 => "优化工具",
                4 => "驱动安装",
                _ => "未知页面"
            };
            _logService.LogInfo($"导航到: {pageName}");

            if (CurrentViewModel is OptimizationViewModel prevOptVm)
                prevOptVm.OnPageHidden();

            CurrentViewModel = index switch
            {
                1 => SystemOverviewViewModel,
                2 => DeploymentViewModel,
                3 => OptimizationViewModel,
                4 => DriverInstallViewModel,
                _ => SystemOverviewViewModel
            };

            if (index == 3 && CurrentViewModel is OptimizationViewModel optVm)
                optVm.OnPageVisible();

            if (index == 4)
            {
                _ = SafeInitAsync(DriverInstallViewModel.InitializeAsync);
            }
        }
    }
}

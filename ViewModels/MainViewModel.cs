using System;
using System.Windows.Input;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IAppInitializationService _initService;
        private readonly IHardwareUpdateService _hardwareUpdateService;
        private readonly INavigationService _navigationService;
        private readonly ILogService _logService;
        private readonly IDialogService _dialogService;
        private readonly IThemeService _themeService;
        private readonly IAppConfigProvider _appConfigProvider;
        private System.Windows.Threading.DispatcherTimer? _progressAnimationTimer;
        private double _targetProgress;

        private bool _isHamburgerMenuOpen;
        private bool _isDarkMode;

        private bool _isInitializing = true;
        private string _initializationStatus = "正在初始化...";
        private double _initializationProgress;
        private bool _showInitializationProgress = true;

        public ViewModelBase CurrentViewModel => _navigationService.CurrentViewModel;

        public INavigationService NavigationService => _navigationService;

        public int SelectedNavIndex
        {
            get => _navigationService.SelectedNavIndex;
            set
            {
                if (value != _navigationService.SelectedNavIndex)
                {
                    _navigationService.NavigateTo(value);
                    OnPropertyChanged();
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

        private int _dialogCount;
        public bool IsDialogOpen => _dialogCount > 0;

        public void PushDialog()
        {
            _dialogCount++;
            OnPropertyChanged(nameof(IsDialogOpen));
        }

        public void PopDialog()
        {
            if (_dialogCount > 0)
                _dialogCount--;
            OnPropertyChanged(nameof(IsDialogOpen));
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
            IAppInitializationService initService,
            IHardwareUpdateService hardwareUpdateService,
            INavigationService navigationService,
            ILogService logService,
            IDialogService dialogService,
            IThemeService themeService,
            IAppConfigProvider appConfigProvider,
            SystemOverviewViewModel systemOverviewViewModel,
            DeploymentViewModel deploymentViewModel,
            OptimizationViewModel optimizationViewModel,
            DriverInstallViewModel driverInstallViewModel)
        {
            _initService = initService;
            _hardwareUpdateService = hardwareUpdateService;
            _navigationService = navigationService;
            _logService = logService;
            _dialogService = dialogService;
            _themeService = themeService;
            _appConfigProvider = appConfigProvider;

            SystemOverviewViewModel = systemOverviewViewModel;
            DeploymentViewModel = deploymentViewModel;
            OptimizationViewModel = optimizationViewModel;
            DriverInstallViewModel = driverInstallViewModel;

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

            _navigationService.CurrentViewModelChanged += vm => OnPropertyChanged(nameof(CurrentViewModel));
            _navigationService.SelectedNavIndexChanged += idx => OnPropertyChanged(nameof(SelectedNavIndex));

            _initService.ProgressChanged += OnInitProgressChanged;
            _initService.InitializationCompleted += OnInitCompleted;
            _initService.DriverInstallWarning += OnDriverInstallWarning;

            _logService.LogInfo("应用程序启动");
            StartProgressAnimation();
            _ = _initService.InitializeAsync(default);
        }

        private void OnInitProgressChanged(string status, double targetProgress)
        {
            _targetProgress = targetProgress;
            InitializationStatus = status;
        }

        private void OnInitCompleted()
        {
            StopProgressAnimation();
            IsInitializing = false;
            _hardwareUpdateService.Start();
        }

        private void OnDriverInstallWarning(PawnIOInstallResult? result)
        {
            if (result == null) return;
            var message = result switch
            {
                PawnIOInstallResult.SetupNotFound => "未找到驱动安装程序，部分硬件控制功能无法使用",
                PawnIOInstallResult.InstallFailed => "驱动安装失败，部分硬件控制功能无法使用",
                _ => "驱动安装异常，部分硬件控制功能无法使用"
            };
            _dialogService.ShowWarning(message, "驱动安装提示");
        }

        public override void Dispose()
        {
            StopProgressAnimation();
            _initService.ProgressChanged -= OnInitProgressChanged;
            _initService.InitializationCompleted -= OnInitCompleted;
            _initService.DriverInstallWarning -= OnDriverInstallWarning;
            (_initService as IDisposable)?.Dispose();

            _hardwareUpdateService.Dispose();

            SystemOverviewViewModel.Dispose();
            DeploymentViewModel.Dispose();
            OptimizationViewModel.Dispose();
            DriverInstallViewModel.Dispose();

            base.Dispose();
        }

        private void StartProgressAnimation()
        {
            _progressAnimationTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(_appConfigProvider.ProgressAnimationIntervalMs)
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
    }
}

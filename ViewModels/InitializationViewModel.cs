using System;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class InitializationViewModel : ViewModelBase
    {
        private readonly IAppInitializationService _initService;
        private readonly IHardwareUpdateService _hardwareUpdateService;
        private readonly IDialogService _dialogService;
        private readonly IAppConfigProvider _appConfigProvider;
        private System.Windows.Threading.DispatcherTimer? _progressAnimationTimer;
        private double _targetProgress;

        private bool _isInitializing = true;
        private string _initializationStatus = "正在初始化...";
        private double _initializationProgress;
        private bool _showInitializationProgress = true;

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

        public InitializationViewModel(
            IAppInitializationService initService,
            IHardwareUpdateService hardwareUpdateService,
            IDialogService dialogService,
            IAppConfigProvider appConfigProvider)
        {
            _initService = initService;
            _hardwareUpdateService = hardwareUpdateService;
            _dialogService = dialogService;
            _appConfigProvider = appConfigProvider;

            _initService.ProgressChanged += OnInitProgressChanged;
            _initService.InitializationCompleted += OnInitCompleted;
            _initService.DriverInstallWarning += OnDriverInstallWarning;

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

        public override void Dispose()
        {
            StopProgressAnimation();
            _initService.ProgressChanged -= OnInitProgressChanged;
            _initService.InitializationCompleted -= OnInitCompleted;
            _initService.DriverInstallWarning -= OnDriverInstallWarning;
            (_initService as IDisposable)?.Dispose();
            _hardwareUpdateService.Dispose();
            base.Dispose();
        }
    }
}

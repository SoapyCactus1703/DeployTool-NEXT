using System;
using System.Windows.Input;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SystemDetailViewModel : HardwareViewModelBase
    {
        private System.Windows.Threading.DispatcherTimer? _refreshTimer;

        public string CpuId => _hardwareMonitor.CpuId;
        public int CpuCoreCount => _hardwareMonitor.CpuCoreCount;
        public int CpuThreadCount => _hardwareMonitor.CpuThreadCount;
        public string CpuCoreText => CpuCoreCount > 0 ? $"{CpuCoreCount} 核 {CpuThreadCount} 线程" : "";

        public GpuInfo[] AllGpus => _hardwareMonitor.Gpus;

        public string MemoryTotalText => FormatHelper.FormatMemorySize(MemoryTotal);
        public string MemoryUsedText => FormatHelper.FormatMemorySize(MemoryTotal - MemoryAvailable);
        public string MemoryAvailableText => FormatHelper.FormatMemorySize(MemoryAvailable);
        public string MemoryLoadPercentText => FormatHelper.FormatPercent(MemoryLoad);
        public RamStickInfo[] RamSticks => _hardwareMonitor.RamSticks;

        public string OsArchitecture => _hardwareMonitor.OsArchitecture;
        public string SystemUptime => _hardwareMonitor.SystemUptime;

        public string MotherboardName => _hardwareMonitor.MotherboardName;
        public string BiosVersion => _hardwareMonitor.BiosVersion;

        public AudioDeviceInfo[] AudioDevices => _hardwareMonitor.AudioDevices;
        public MonitorInfo[] Monitors => _hardwareMonitor.Monitors;
        public bool HasAudioDevices => AudioDevices?.Length > 0;
        public bool HasMonitors => Monitors?.Length > 0;

        private static readonly string[] _dynamicProperties =
        {
            nameof(CpuLoad), nameof(CpuTemperature), nameof(CpuFrequency),
            nameof(CpuLoadText), nameof(CpuTemperatureText), nameof(CpuFrequencyText),
            nameof(GpuLoad), nameof(GpuTemperature), nameof(GpuMemoryUsed),
            nameof(GpuLoadText), nameof(GpuTemperatureText), nameof(GpuMemoryText),
            nameof(MemoryLoad), nameof(MemoryAvailable),
            nameof(MemoryUsedText), nameof(MemoryAvailableText), nameof(MemoryLoadPercentText),
            nameof(Disks), nameof(Networks), nameof(SystemUptime),
            nameof(AllGpus)
        };

        public ICommand CloseCommand { get; }

        public SystemDetailViewModel(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
            : base(hardwareMonitor, dialogService)
        {
            CloseCommand = new RelayCommand(_ => CloseWindow());

            _refreshTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _refreshTimer.Tick += RefreshTimer_Tick;
            _refreshTimer.Start();
        }

        private void RefreshTimer_Tick(object? sender, EventArgs e)
        {
            UpdateData();
        }

        public void UpdateData()
        {
            UpdateDynamicProperties(_dynamicProperties);
        }

        private void CloseWindow()
        {
            _dialogService.CloseSystemDetailWindow();
        }

        public override void Dispose()
        {
            if (_refreshTimer != null)
            {
                _refreshTimer.Stop();
                _refreshTimer.Tick -= RefreshTimer_Tick;
                _refreshTimer = null;
            }
            base.Dispose();
        }
    }
}

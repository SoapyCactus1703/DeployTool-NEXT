using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SystemDetailViewModel : ViewModelBase
    {
        private readonly IHardwareMonitorService _hardwareMonitor;
        private readonly IDialogService _dialogService;
        private readonly Dictionary<string, object?> _cachedValues = new();
        private System.Windows.Threading.DispatcherTimer? _refreshTimer;

        public string CpuName => _hardwareMonitor.CpuName;
        public float CpuLoad => _hardwareMonitor.CpuLoad;
        public float CpuTemperature => _hardwareMonitor.CpuTemperature;
        public float CpuFrequency => _hardwareMonitor.CpuFrequency;
        public string CpuId => _hardwareMonitor.CpuId;
        public int CpuCoreCount => _hardwareMonitor.CpuCoreCount;
        public int CpuThreadCount => _hardwareMonitor.CpuThreadCount;
        public string CpuLoadText => FormatHelper.FormatPercent(CpuLoad);
        public string CpuTemperatureText => FormatHelper.FormatTemperature(CpuTemperature);
        public string CpuFrequencyText => FormatHelper.FormatFrequency(CpuFrequency);
        public string CpuCoreText => CpuCoreCount > 0 ? $"{CpuCoreCount} 核 {CpuThreadCount} 线程" : "";

        public GpuInfo[] AllGpus => _hardwareMonitor.Gpus;
        public int GpuCount => _hardwareMonitor.GpuCount;

        public string GpuName => _hardwareMonitor.GpuName;
        public float GpuLoad => _hardwareMonitor.GpuLoad;
        public float GpuTemperature => _hardwareMonitor.GpuTemperature;
        public float GpuMemoryUsed => _hardwareMonitor.GpuMemoryUsed;
        public float GpuMemoryTotal => _hardwareMonitor.GpuMemoryTotal;
        public string GpuDriverVersion => _hardwareMonitor.GpuDriverVersion;
        public string GpuLoadText => FormatHelper.FormatPercent(GpuLoad);
        public string GpuTemperatureText => FormatHelper.FormatTemperature(GpuTemperature);
        public string GpuMemoryText => FormatHelper.FormatGpuMemory(GpuMemoryUsed, GpuMemoryTotal);

        public int CurrentGpuIndex => _hardwareMonitor.CurrentGpuIndex;
        public bool HasMultipleGpus => _hardwareMonitor.GpuCount > 1;
        public string GpuIndexText => GpuCount > 1 ? $"{CurrentGpuIndex + 1}/{GpuCount}" : "";

        public float MemoryLoad => _hardwareMonitor.MemoryLoad;
        public float MemoryAvailable => _hardwareMonitor.MemoryAvailable;
        public float MemoryTotal => _hardwareMonitor.MemoryTotal;
        public string MemoryInfo => _hardwareMonitor.MemoryInfo;
        public string MemoryTotalText => FormatHelper.FormatMemorySize(MemoryTotal);
        public string MemoryUsedText => FormatHelper.FormatMemorySize(MemoryTotal - MemoryAvailable);
        public string MemoryAvailableText => FormatHelper.FormatMemorySize(MemoryAvailable);
        public string MemoryLoadPercentText => FormatHelper.FormatPercent(MemoryLoad);
        public RamStickInfo[] RamSticks => _hardwareMonitor.RamSticks;

        public DiskInfo[] Disks => _hardwareMonitor.Disks;
        public NetworkInfo[] Networks => _hardwareMonitor.Networks;

        public string OsName => _hardwareMonitor.OsName;
        public string OsVersion => _hardwareMonitor.OsVersion;
        public string OsInstallDate => _hardwareMonitor.OsInstallDate;
        public string OsArchitecture => _hardwareMonitor.OsArchitecture;
        public string SystemUptime => _hardwareMonitor.SystemUptime;
        public bool WindowsActivated => _hardwareMonitor.WindowsActivated;
        public bool OfficeInstalled => _hardwareMonitor.OfficeInstalled;
        public bool OfficeActivated => _hardwareMonitor.OfficeActivated;
        public string WindowsActivationText => WindowsActivated ? "已激活" : "未激活";
        public string OfficeActivationText => OfficeInstalled
            ? (OfficeActivated ? "已激活" : "未激活")
            : "未安装";

        public string MotherboardName => _hardwareMonitor.MotherboardName;
        public string BiosVersion => _hardwareMonitor.BiosVersion;

        public string MachineName => _hardwareMonitor.MachineName;
        public string UserName => _hardwareMonitor.UserName;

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
            nameof(Disks), nameof(Networks), nameof(SystemUptime)
        };

        public ICommand CloseCommand { get; }
        public ICommand BackCommand { get; }

        public SystemDetailViewModel(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
        {
            _hardwareMonitor = hardwareMonitor;
            _dialogService = dialogService;
            CloseCommand = new RelayCommand(_ => CloseWindow());
            BackCommand = new RelayCommand(_ => CloseWindow());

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
            foreach (var name in _dynamicProperties)
            {
                NotifyIfChanged(name);
            }
        }

        private void NotifyIfChanged(string propertyName)
        {
            var value = GetType().GetProperty(propertyName)?.GetValue(this);

            if (_cachedValues.TryGetValue(propertyName, out var cached))
            {
                if (Equals(cached, value)) return;
            }

            _cachedValues[propertyName] = value;
            OnPropertyChanged(propertyName);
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

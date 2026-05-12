using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SystemDetailViewModel : HardwareViewModelBase
    {
        private System.Windows.Threading.DispatcherTimer? _refreshTimer;
        private int _selectedSection;

        public int SelectedSection
        {
            get => _selectedSection;
            set
            {
                if (_selectedSection != value)
                {
                    _selectedSection = value;
                    OnPropertyChanged();
                }
            }
        }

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

        public string ComputerModelText
        {
            get
            {
                var model = ComputerModel;
                var manufacturer = ComputerManufacturer;
                if (string.IsNullOrEmpty(model) || model == "To be filled by O.E.M.")
                    return MotherboardName;
                if (!string.IsNullOrEmpty(manufacturer) && !model.StartsWith(manufacturer))
                    return $"{manufacturer} {model}";
                return model;
            }
        }

        public string GpuSummaryText
        {
            get
            {
                var gpus = AllGpus;
                if (gpus == null || gpus.Length == 0) return "未检测到";
                return string.Join(Environment.NewLine, gpus.Select(g => g.Name));
            }
        }

        public string MonitorSummaryText
        {
            get
            {
                var monitors = Monitors;
                if (monitors == null || monitors.Length == 0) return "未检测到";
                return string.Join(Environment.NewLine, monitors.Select(m =>
                {
                    var parts = new List<string>();
                    if (!string.IsNullOrEmpty(m.Manufacturer)) parts.Add(m.Manufacturer);
                    parts.Add(m.Name);
                    if (!string.IsNullOrEmpty(m.CurrentResolution)) parts.Add(m.CurrentResolution);
                    if (m.RefreshRate > 0) parts.Add($"{m.RefreshRate}Hz");
                    return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)));
                }));
            }
        }

        public string AudioSummaryText
        {
            get
            {
                var devices = AudioDevices;
                if (devices == null || devices.Length == 0) return "未检测到";
                return string.Join(Environment.NewLine, devices.Select(d => d.Name));
            }
        }

        public string DiskSummaryText
        {
            get
            {
                var disks = Disks;
                if (disks == null || disks.Length == 0) return "未检测到";
                return string.Join(Environment.NewLine, disks.Select(d => d.ModelText));
            }
        }

        public string NetworkSummaryText
        {
            get
            {
                var nets = Networks;
                if (nets == null || nets.Length == 0) return "未检测到";
                return string.Join(Environment.NewLine, nets.Select(n => n.AdapterName));
            }
        }

        private static readonly string[] _dynamicProperties =
        {
            nameof(CpuLoad), nameof(CpuTemperature), nameof(CpuFrequency),
            nameof(CpuLoadText), nameof(CpuTemperatureText), nameof(CpuFrequencyText),
            nameof(CpuL2CacheSize), nameof(CpuL3CacheSize), nameof(CpuManufacturer),
            nameof(CpuL2CacheText), nameof(CpuL3CacheText),
            nameof(CpuSocket), nameof(CpuVoltage), nameof(CpuPower),
            nameof(CpuStepping), nameof(CpuRevision), nameof(CpuProcess), nameof(CpuTdp),
            nameof(CpuVoltageText), nameof(CpuPowerText),
            nameof(CpuCores), nameof(HasCpuCoreTemperatures),
            nameof(GpuLoad), nameof(GpuTemperature), nameof(GpuMemoryUsed),
            nameof(GpuLoadText), nameof(GpuTemperatureText), nameof(GpuMemoryText),
            nameof(MemoryLoad), nameof(MemoryAvailable),
            nameof(MemoryUsedText), nameof(MemoryAvailableText), nameof(MemoryLoadPercentText),
            nameof(Disks), nameof(Networks), nameof(SystemUptime),
            nameof(AllGpus), nameof(DiskSummaryText), nameof(NetworkSummaryText),
            nameof(WindowsActivated), nameof(WindowsActivationText),
            nameof(OfficeInstalled), nameof(OfficeActivated), nameof(OfficeActivationText),
            nameof(BiosManufacturer), nameof(BiosDate),
            nameof(DotNetVersion), nameof(SecureBootStatus), nameof(BiosMode),
            nameof(PowerPlan), nameof(VirtualMemoryTotal)
        };

        public ICommand CloseCommand { get; }

        public SystemDetailViewModel(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
            : base(hardwareMonitor, dialogService)
        {
            _selectedSection = 0;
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

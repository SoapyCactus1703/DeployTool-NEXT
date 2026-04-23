using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Windows.Input;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SystemOverviewViewModel : ViewModelBase
    {
        private const int MaxNetworkHistoryPoints = 120;

        private readonly IHardwareMonitorService _hardwareMonitor;
        private readonly IDialogService _dialogService;
        private readonly Dictionary<string, object?> _cachedValues = new();
        private readonly Dictionary<string, Func<object?>> _propertyGetters = new();
        private readonly Queue<double> _networkDownloadHistory = new();
        private readonly Queue<double> _networkUploadHistory = new();
        private double _networkPeakSpeed = 1;

        public event Action<float, float>? DataUpdated;

        public string CpuName => _hardwareMonitor.CpuName;
        public float CpuLoad => _hardwareMonitor.CpuLoad;
        public float CpuTemperature => _hardwareMonitor.CpuTemperature;
        public float CpuFrequency => _hardwareMonitor.CpuFrequency;
        public string CpuLoadText => FormatHelper.FormatPercent(CpuLoad);
        public string CpuTemperatureText => FormatHelper.FormatTemperature(CpuTemperature);
        public string CpuFrequencyText => FormatHelper.FormatFrequency(CpuFrequency);

        public double CpuTemperaturePercent => Math.Min(CpuTemperature, 100);
        public string CpuTemperaturePercentText => FormatHelper.FormatTemperature(CpuTemperature);

        public string GpuName => _hardwareMonitor.GpuName;
        public float GpuLoad => _hardwareMonitor.GpuLoad;
        public float GpuTemperature => _hardwareMonitor.GpuTemperature;
        public float GpuMemoryUsed => _hardwareMonitor.GpuMemoryUsed;
        public float GpuMemoryTotal => _hardwareMonitor.GpuMemoryTotal;
        public float GpuMemoryFree => _hardwareMonitor.GpuMemoryFree;
        public string GpuDriverVersion => _hardwareMonitor.GpuDriverVersion;
        public string GpuLoadText => FormatHelper.FormatPercent(GpuLoad);
        public string GpuTemperatureText => FormatHelper.FormatTemperature(GpuTemperature);
        public string GpuMemoryText => FormatHelper.FormatGpuMemory(GpuMemoryUsed, GpuMemoryTotal);

        public double GpuTemperaturePercent => Math.Min(GpuTemperature, 100);
        public string GpuTemperaturePercentText => FormatHelper.FormatTemperature(GpuTemperature);

        public int GpuCount => _hardwareMonitor.GpuCount;
        public int CurrentGpuIndex => _hardwareMonitor.CurrentGpuIndex;
        public bool HasMultipleGpus => _hardwareMonitor.GpuCount > 1;
        public bool CanSwitchToPrevGpu => _hardwareMonitor.CurrentGpuIndex > 0;
        public bool CanSwitchToNextGpu => _hardwareMonitor.CurrentGpuIndex < _hardwareMonitor.GpuCount - 1;
        public string GpuIndexText => GpuCount > 1 ? $"{CurrentGpuIndex + 1}/{GpuCount}" : "";

        public ICommand PrevGpuCommand { get; }
        public ICommand NextGpuCommand { get; }
        public ICommand ShowDetailCommand { get; }

        public float MemoryLoad => _hardwareMonitor.MemoryLoad;
        public float MemoryAvailable => _hardwareMonitor.MemoryAvailable;
        public float MemoryTotal => _hardwareMonitor.MemoryTotal;
        public string MemoryInfo => _hardwareMonitor.MemoryInfo;
        public string MemoryLoadText => MemoryInfo;
        public string MemoryAvailableText => $"可用：{MemoryAvailable:F1} GB";

        public float CpuFanSpeed => _hardwareMonitor.CpuFanSpeed;
        public float GpuFanSpeed => _hardwareMonitor.GpuFanSpeed;
        public string CpuFanSpeedText => CpuFanSpeed > 0 ? $"{(int)CpuFanSpeed} RPM" : "-- RPM";
        public string GpuFanSpeedText => GpuFanSpeed > 0 ? $"{(int)GpuFanSpeed} RPM" : "-- RPM";

        public DiskInfo[] Disks => _hardwareMonitor.Disks;
        public NetworkInfo[] Networks => _hardwareMonitor.Networks;

        public float TotalDownloadSpeed
        {
            get
            {
                var nets = _hardwareMonitor.Networks;
                if (nets == null) return 0;
                float total = 0;
                foreach (var n in nets) total += n.DownloadSpeed;
                return total;
            }
        }

        public float TotalUploadSpeed
        {
            get
            {
                var nets = _hardwareMonitor.Networks;
                if (nets == null) return 0;
                float total = 0;
                foreach (var n in nets) total += n.UploadSpeed;
                return total;
            }
        }

        public string TotalDownloadSpeedText => FormatHelper.FormatNetworkSpeed(TotalDownloadSpeed);
        public string TotalUploadSpeedText => FormatHelper.FormatNetworkSpeed(TotalUploadSpeed);

        public string OsName => _hardwareMonitor.OsName;
        public string OsVersion => _hardwareMonitor.OsVersion;
        public string OsInstallDate => _hardwareMonitor.OsInstallDate;
        public bool WindowsActivated => _hardwareMonitor.WindowsActivated;
        public bool OfficeInstalled => _hardwareMonitor.OfficeInstalled;
        public bool OfficeActivated => _hardwareMonitor.OfficeActivated;
        public string WindowsActivationText => WindowsActivated ? "已激活" : "未激活";
        public string OfficeActivationText => OfficeInstalled
            ? (OfficeActivated ? "已激活" : "未激活")
            : "未安装";

        public string MachineName => _hardwareMonitor.MachineName;
        public string UserName => _hardwareMonitor.UserName;
        public string MonitorDebugInfo => _hardwareMonitor.MonitorDebugInfo;

        private static readonly string[] _dynamicProperties =
        {
            nameof(CpuLoad), nameof(CpuTemperature), nameof(CpuFrequency),
            nameof(CpuLoadText), nameof(CpuTemperatureText), nameof(CpuFrequencyText),
            nameof(CpuTemperaturePercent), nameof(CpuTemperaturePercentText),
            nameof(GpuLoad), nameof(GpuTemperature), nameof(GpuMemoryUsed),
            nameof(GpuLoadText), nameof(GpuTemperatureText), nameof(GpuMemoryText),
            nameof(GpuTemperaturePercent), nameof(GpuTemperaturePercentText),
            nameof(MemoryLoad), nameof(MemoryAvailable), nameof(MemoryLoadText), nameof(MemoryAvailableText),
            nameof(CpuFanSpeed), nameof(GpuFanSpeed), nameof(CpuFanSpeedText), nameof(GpuFanSpeedText),
            nameof(Disks), nameof(Networks),
            nameof(TotalDownloadSpeed), nameof(TotalUploadSpeed),
            nameof(TotalDownloadSpeedText), nameof(TotalUploadSpeedText)
        };

        private static readonly string[] _staticProperties =
        {
            nameof(CpuName), nameof(GpuName), nameof(GpuDriverVersion),
            nameof(GpuCount), nameof(CurrentGpuIndex), nameof(HasMultipleGpus),
            nameof(CanSwitchToPrevGpu), nameof(CanSwitchToNextGpu), nameof(GpuIndexText),
            nameof(MemoryTotal), nameof(MemoryInfo),
            nameof(OsName), nameof(OsVersion), nameof(OsInstallDate),
            nameof(WindowsActivated), nameof(OfficeInstalled), nameof(OfficeActivated),
            nameof(WindowsActivationText), nameof(OfficeActivationText),
            nameof(MachineName), nameof(UserName), nameof(MonitorDebugInfo)
        };

        public SystemOverviewViewModel(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
        {
            _hardwareMonitor = hardwareMonitor;
            _dialogService = dialogService;
            PrevGpuCommand = new RelayCommand(_ => SwitchToPrevGpu(), _ => CanSwitchToPrevGpu);
            NextGpuCommand = new RelayCommand(_ => SwitchToNextGpu(), _ => CanSwitchToNextGpu);
            ShowDetailCommand = new RelayCommand(_ => ShowDetail());

            CompilePropertyGetters();
        }

        private void CompilePropertyGetters()
        {
            var allProperties = _dynamicProperties.Concat(_staticProperties);
            var param = Expression.Parameter(typeof(object), "obj");

            foreach (var name in allProperties)
            {
                var prop = GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) continue;

                var castThis = Expression.Convert(param, GetType());
                var propAccess = Expression.Property(castThis, prop);
                var castResult = Expression.Convert(propAccess, typeof(object));
                var lambda = Expression.Lambda<Func<object?, object>>(castResult, param);
                var compiled = lambda.Compile();
                _propertyGetters[name] = () => compiled(this);
            }
        }

        private void SwitchToPrevGpu()
        {
            if (_hardwareMonitor.CurrentGpuIndex > 0)
            {
                _hardwareMonitor.SwitchGpu(_hardwareMonitor.CurrentGpuIndex - 1);
                NotifyGpuChanged();
            }
        }

        private void SwitchToNextGpu()
        {
            if (_hardwareMonitor.CurrentGpuIndex < _hardwareMonitor.GpuCount - 1)
            {
                _hardwareMonitor.SwitchGpu(_hardwareMonitor.CurrentGpuIndex + 1);
                NotifyGpuChanged();
            }
        }

        private void NotifyGpuChanged()
        {
            OnPropertyChanged(nameof(GpuName));
            OnPropertyChanged(nameof(GpuLoad));
            OnPropertyChanged(nameof(GpuTemperature));
            OnPropertyChanged(nameof(GpuMemoryUsed));
            OnPropertyChanged(nameof(GpuMemoryTotal));
            OnPropertyChanged(nameof(GpuMemoryFree));
            OnPropertyChanged(nameof(GpuDriverVersion));
            OnPropertyChanged(nameof(GpuLoadText));
            OnPropertyChanged(nameof(GpuTemperatureText));
            OnPropertyChanged(nameof(GpuMemoryText));
            OnPropertyChanged(nameof(GpuTemperaturePercent));
            OnPropertyChanged(nameof(GpuTemperaturePercentText));
            OnPropertyChanged(nameof(CurrentGpuIndex));
            OnPropertyChanged(nameof(CanSwitchToPrevGpu));
            OnPropertyChanged(nameof(CanSwitchToNextGpu));
            OnPropertyChanged(nameof(GpuIndexText));
        }

        private void ShowDetail()
        {
            _dialogService.ShowSystemDetailWindow();
        }

        public void UpdateData()
        {
            foreach (var name in _dynamicProperties)
            {
                NotifyIfChanged(name);
            }

            var dl = Math.Max(0, (double)TotalDownloadSpeed);
            var ul = Math.Max(0, (double)TotalUploadSpeed);

            _networkDownloadHistory.Enqueue(dl);
            _networkUploadHistory.Enqueue(ul);

            while (_networkDownloadHistory.Count > MaxNetworkHistoryPoints)
                _networkDownloadHistory.Dequeue();
            while (_networkUploadHistory.Count > MaxNetworkHistoryPoints)
                _networkUploadHistory.Dequeue();

            var currentMax = Math.Max(dl, ul);
            _networkPeakSpeed = Math.Max(_networkPeakSpeed * 0.95, currentMax);
            _networkPeakSpeed = Math.Max(_networkPeakSpeed, 1);

            DataUpdated?.Invoke(TotalDownloadSpeed, TotalUploadSpeed);
        }

        public (double[] Downloads, double[] Uploads, double PeakSpeed) GetNetworkHistory()
        {
            return (_networkDownloadHistory.ToArray(), _networkUploadHistory.ToArray(), _networkPeakSpeed);
        }

        public void InitializeData()
        {
            foreach (var name in _staticProperties)
            {
                OnPropertyChanged(name);
            }
            foreach (var name in _dynamicProperties)
            {
                OnPropertyChanged(name);
                _cachedValues.Remove(name);
            }
        }

        private void NotifyIfChanged(string propertyName)
        {
            object? value;
            if (_propertyGetters.TryGetValue(propertyName, out var getter))
            {
                value = getter();
            }
            else
            {
                value = GetType().GetProperty(propertyName)?.GetValue(this);
            }

            if (_cachedValues.TryGetValue(propertyName, out var cached))
            {
                if (Equals(cached, value)) return;
            }

            _cachedValues[propertyName] = value;
            OnPropertyChanged(propertyName);
        }

        public string FormatDiskSize(long bytes) => FormatHelper.FormatDiskSize(bytes);

        public string FormatNetworkSpeed(float bytesPerSecond) => FormatHelper.FormatNetworkSpeed(bytesPerSecond);
    }
}

using System;
using System.Threading.Tasks;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IHardwareMonitorService : IDisposable
    {
        Task InitializeAsync();
        void Update();

        string CpuName { get; }
        float CpuLoad { get; }
        float CpuTemperature { get; }
        float CpuFrequency { get; }
        int CpuL2CacheSize { get; }
        int CpuL3CacheSize { get; }
        string CpuManufacturer { get; }
        string CpuSocket { get; }
        float CpuVoltage { get; }
        float CpuPower { get; }
        string CpuStepping { get; }
        string CpuRevision { get; }
        string CpuProcess { get; }
        string CpuTdp { get; }
        CpuCoreInfo[] CpuCores { get; }

        string GpuName { get; }
        float GpuLoad { get; }
        float GpuTemperature { get; }
        float GpuMemoryUsed { get; }
        float GpuMemoryTotal { get; }
        float GpuMemoryFree { get; }
        string GpuDriverVersion { get; }
        GpuInfo[] Gpus { get; }
        int GpuCount { get; }
        int CurrentGpuIndex { get; }
        void SwitchGpu(int index);

        float MemoryLoad { get; }
        float MemoryAvailable { get; }
        float MemoryTotal { get; }
        string MemoryInfo { get; }

        float CpuFanSpeed { get; }
        float GpuFanSpeed { get; }

        DiskInfo[] Disks { get; }
        NetworkInfo[] Networks { get; }

        string OsName { get; }
        string OsVersion { get; }
        string OsInstallDate { get; }
        bool WindowsActivated { get; }
        bool OfficeInstalled { get; }
        bool OfficeActivated { get; }

        string MotherboardName { get; }
        string BiosVersion { get; }
        string BiosManufacturer { get; }
        string BiosDate { get; }
        string ComputerModel { get; }
        string ComputerManufacturer { get; }
        string CpuId { get; }
        int CpuCoreCount { get; }
        int CpuThreadCount { get; }
        string OsArchitecture { get; }
        string SystemUptime { get; }
        RamStickInfo[] RamSticks { get; }
        AudioDeviceInfo[] AudioDevices { get; }
        MonitorInfo[] Monitors { get; }

        string MachineName { get; }
        string UserName { get; }
        string MonitorDebugInfo { get; }

        string DotNetVersion { get; }
        string SecureBootStatus { get; }
        string BiosMode { get; }
        string PowerPlan { get; }
        string VirtualMemoryTotal { get; }
    }

    public class GpuInfo : ObservableObject
    {
        private string _name = "Unknown GPU";
        private float _load;
        private float _temperature;
        private float _memoryUsed;
        private float _memoryTotal;
        private string _driverVersion = "";
        private bool _isDiscrete;
        private int _index;
        private string _driverDate = "";
        private string _currentResolution = "";
        private int _currentRefreshRate;
        private float _coreClock;
        private float _memoryClock;
        private float _powerConsumption;
        private float _hotspotTemperature;

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public float Load
        {
            get => _load;
            set => SetProperty(ref _load, value);
        }

        public float Temperature
        {
            get => _temperature;
            set => SetProperty(ref _temperature, value);
        }

        public float MemoryUsed
        {
            get => _memoryUsed;
            set { if (SetProperty(ref _memoryUsed, value)) OnPropertyChanged(nameof(MemoryFree)); }
        }

        public float MemoryTotal
        {
            get => _memoryTotal;
            set { if (SetProperty(ref _memoryTotal, value)) OnPropertyChanged(nameof(MemoryFree)); }
        }

        public float MemoryFree => Math.Max(0, _memoryTotal - _memoryUsed);

        public string DriverVersion
        {
            get => _driverVersion;
            set => SetProperty(ref _driverVersion, value);
        }

        public bool IsDiscrete
        {
            get => _isDiscrete;
            set => SetProperty(ref _isDiscrete, value);
        }

        public int Index
        {
            get => _index;
            set => SetProperty(ref _index, value);
        }

        public string DriverDate
        {
            get => _driverDate;
            set => SetProperty(ref _driverDate, value);
        }

        public string CurrentResolution
        {
            get => _currentResolution;
            set => SetProperty(ref _currentResolution, value);
        }

        public int CurrentRefreshRate
        {
            get => _currentRefreshRate;
            set => SetProperty(ref _currentRefreshRate, value);
        }

        public float CoreClock
        {
            get => _coreClock;
            set => SetProperty(ref _coreClock, value);
        }

        public float MemoryClock
        {
            get => _memoryClock;
            set => SetProperty(ref _memoryClock, value);
        }

        public float PowerConsumption
        {
            get => _powerConsumption;
            set => SetProperty(ref _powerConsumption, value);
        }

        public float HotspotTemperature
        {
            get => _hotspotTemperature;
            set => SetProperty(ref _hotspotTemperature, value);
        }
    }

    public class DiskInfo : ObservableObject
    {
        private string _name = string.Empty;
        private string _model = string.Empty;
        private long _totalSize;
        private long _usedSize;
        private string _serialNumber = string.Empty;
        private string _interfaceType = string.Empty;
        private string _mediaType = string.Empty;
        private string _firmwareRevision = string.Empty;
        private int _partitionCount;
        private float _temperature;
        private float _readSpeed;
        private float _writeSpeed;
        private string _smartStatus = string.Empty;
        private float? _remainingLife;
        private long? _powerOnHours;
        private long? _totalWritesGb;
        private string _deviceId = string.Empty;
        private string _pnpDeviceId = string.Empty;
        private PartitionInfo[] _partitions = Array.Empty<PartitionInfo>();

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string Model
        {
            get => _model;
            set { if (SetProperty(ref _model, value)) OnPropertyChanged(nameof(ModelText)); }
        }

        public long TotalSize
        {
            get => _totalSize;
            set { if (SetProperty(ref _totalSize, value)) OnPropertyChanged(nameof(TotalSizeText)); }
        }

        public long UsedSize
        {
            get => _usedSize;
            set => SetProperty(ref _usedSize, value);
        }

        public string SerialNumber
        {
            get => _serialNumber;
            set => SetProperty(ref _serialNumber, value);
        }

        public string InterfaceType
        {
            get => _interfaceType;
            set => SetProperty(ref _interfaceType, value);
        }

        public string MediaType
        {
            get => _mediaType;
            set
            {
                if (SetProperty(ref _mediaType, value))
                {
                    OnPropertyChanged(nameof(IsSsd));
                    OnPropertyChanged(nameof(MediaTypeText));
                }
            }
        }

        public string FirmwareRevision
        {
            get => _firmwareRevision;
            set => SetProperty(ref _firmwareRevision, value);
        }

        public int PartitionCount
        {
            get => _partitionCount;
            set => SetProperty(ref _partitionCount, value);
        }

        public float Temperature
        {
            get => _temperature;
            set { if (SetProperty(ref _temperature, value)) OnPropertyChanged(nameof(TemperatureText)); }
        }

        public float ReadSpeed
        {
            get => _readSpeed;
            set => SetProperty(ref _readSpeed, value);
        }

        public float WriteSpeed
        {
            get => _writeSpeed;
            set => SetProperty(ref _writeSpeed, value);
        }

        public string SmartStatus
        {
            get => _smartStatus;
            set { if (SetProperty(ref _smartStatus, value)) OnPropertyChanged(nameof(SmartStatusColor)); }
        }

        public float? RemainingLife
        {
            get => _remainingLife;
            set { if (SetProperty(ref _remainingLife, value)) OnPropertyChanged(nameof(RemainingLifeText)); }
        }

        public long? PowerOnHours
        {
            get => _powerOnHours;
            set { if (SetProperty(ref _powerOnHours, value)) OnPropertyChanged(nameof(PowerOnHoursText)); }
        }

        public long? TotalWritesGb
        {
            get => _totalWritesGb;
            set { if (SetProperty(ref _totalWritesGb, value)) OnPropertyChanged(nameof(TotalWritesText)); }
        }

        public string DeviceId
        {
            get => _deviceId;
            set => SetProperty(ref _deviceId, value);
        }

        public string PnpDeviceId
        {
            get => _pnpDeviceId;
            set
            {
                if (SetProperty(ref _pnpDeviceId, value))
                {
                    OnPropertyChanged(nameof(IsSsd));
                    OnPropertyChanged(nameof(MediaTypeText));
                }
            }
        }

        public PartitionInfo[] Partitions
        {
            get => _partitions;
            set => SetProperty(ref _partitions, value);
        }

        public bool IsSsd
        {
            get
            {
                if (_mediaType.IndexOf("SSD", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (_mediaType.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (_interfaceType.Equals("NVMe", StringComparison.OrdinalIgnoreCase)) return true;
                if (_pnpDeviceId.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (_pnpDeviceId.IndexOf("NVM", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (_mediaType.IndexOf("Fixed hard disk media", StringComparison.OrdinalIgnoreCase) >= 0
                    && _pnpDeviceId.IndexOf("SCSI\\Disk", StringComparison.OrdinalIgnoreCase) >= 0
                    && _pnpDeviceId.IndexOf("USB", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return true;
                }
                return false;
            }
        }

        public string MediaTypeText => IsSsd ? "SSD" : "HDD";

        public string ModelText => string.IsNullOrEmpty(_model) ? "未知磁盘" : _model;

        public string TotalSizeText => FormatHelper.FormatDiskSize(_totalSize);

        public string TemperatureText => _temperature > 0 ? $"{(int)_temperature}°C" : "--°C";

        public string SmartStatusColor => _smartStatus switch
        {
            "OK" => "Good",
            "Degraded" => "Warning",
            "Bad" => "Error",
            _ => "Unknown"
        };

        public string RemainingLifeText => _remainingLife.HasValue ? $"{_remainingLife.Value:F0}%" : "--";

        public string PowerOnHoursText => _powerOnHours.HasValue ? $"{_powerOnHours.Value:N0} 小时" : "--";

        public string TotalWritesText => _totalWritesGb.HasValue
            ? _totalWritesGb.Value >= 1024 ? $"{_totalWritesGb.Value / 1024.0:F1} TB" : $"{_totalWritesGb.Value:F0} GB"
            : "--";
    }

    public class PartitionInfo : ObservableObject
    {
        private string _driveLetter = string.Empty;
        private string _label = string.Empty;
        private long _totalSize;
        private long _usedSize;
        private long _freeSize;
        private float _usedPercent;

        public string DriveLetter
        {
            get => _driveLetter;
            set => SetProperty(ref _driveLetter, value);
        }

        public string Label
        {
            get => _label;
            set => SetProperty(ref _label, value);
        }

        public long TotalSize
        {
            get => _totalSize;
            set { if (SetProperty(ref _totalSize, value)) OnPropertyChanged(nameof(TotalSizeText)); }
        }

        public long UsedSize
        {
            get => _usedSize;
            set => SetProperty(ref _usedSize, value);
        }

        public long FreeSize
        {
            get => _freeSize;
            set { if (SetProperty(ref _freeSize, value)) OnPropertyChanged(nameof(FreeSizeText)); }
        }

        public float UsedPercent
        {
            get => _usedPercent;
            set => SetProperty(ref _usedPercent, value);
        }

        public string TotalSizeText => FormatHelper.FormatDiskSize(TotalSize);
        public string UsedSizeText => FormatHelper.FormatDiskSize(UsedSize);
        public string FreeSizeText => FormatHelper.FormatDiskSize(FreeSize);
    }

    public class NetworkInfo : ObservableObject
    {
        private string _name = string.Empty;
        private string _adapterName = string.Empty;
        private string _ipAddress = string.Empty;
        private string _macAddress = string.Empty;
        private string _subnetMask = string.Empty;
        private string _gateway = string.Empty;
        private float _downloadSpeed;
        private float _uploadSpeed;
        private string _driverVersion = "";
        private long _linkSpeed;
        private bool _dhcpEnabled;
        private string _dnsServers = "";

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string AdapterName
        {
            get => _adapterName;
            set => SetProperty(ref _adapterName, value);
        }

        public string IpAddress
        {
            get => _ipAddress;
            set => SetProperty(ref _ipAddress, value);
        }

        public string MacAddress
        {
            get => _macAddress;
            set => SetProperty(ref _macAddress, value);
        }

        public string SubnetMask
        {
            get => _subnetMask;
            set => SetProperty(ref _subnetMask, value);
        }

        public string Gateway
        {
            get => _gateway;
            set => SetProperty(ref _gateway, value);
        }

        public float DownloadSpeed
        {
            get => _downloadSpeed;
            set => SetProperty(ref _downloadSpeed, value);
        }

        public float UploadSpeed
        {
            get => _uploadSpeed;
            set => SetProperty(ref _uploadSpeed, value);
        }

        public string DriverVersion
        {
            get => _driverVersion;
            set => SetProperty(ref _driverVersion, value);
        }

        public long LinkSpeed
        {
            get => _linkSpeed;
            set { if (SetProperty(ref _linkSpeed, value)) OnPropertyChanged(nameof(LinkSpeedText)); }
        }

        public bool DhcpEnabled
        {
            get => _dhcpEnabled;
            set => SetProperty(ref _dhcpEnabled, value);
        }

        public string DnsServers
        {
            get => _dnsServers;
            set => SetProperty(ref _dnsServers, value);
        }

        public string LinkSpeedText
        {
            get
            {
                if (_linkSpeed <= 0) return "";
                var bps = _linkSpeed;
                if (bps >= 1_000_000_000) return $"{bps / 1_000_000_000.0:F0} Gbps";
                if (bps >= 1_000_000) return $"{bps / 1_000_000.0:F0} Mbps";
                return $"{bps / 1_000.0:F0} Kbps";
            }
        }

        public void UpdateSpeed(float downloadSpeed, float uploadSpeed)
        {
            DownloadSpeed = downloadSpeed;
            UploadSpeed = uploadSpeed;
        }
    }

    public class RamStickInfo
    {
        public string Capacity { get; set; } = "";
        public string Type { get; set; } = "";
        public string Speed { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string Slot { get; set; } = "";
        public string PartNumber { get; set; } = "";
        public string Voltage { get; set; } = "";
        public string FormFactor { get; set; } = "";
        public string SerialNumber { get; set; } = "";
        public string BusWidth { get; set; } = "";
    }

    public class AudioDeviceInfo
    {
        public string Name { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class MonitorInfo
    {
        public string Name { get; set; } = "";
        public string Resolution { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string CurrentResolution { get; set; } = "";
        public int RefreshRate { get; set; }
    }

    public class CpuCoreInfo : ObservableObject
    {
        private int _coreIndex;
        private float _temperature;
        private float _load;
        private float _minTemperature = float.NaN;
        private float _maxTemperature = float.NaN;
        private float _avgTemperature;

        private float _internalMinTemp = float.MaxValue;
        private float _internalMaxTemp = float.MinValue;
        private double _tempSum;
        private int _tempCount;

        public int CoreIndex
        {
            get => _coreIndex;
            set { if (SetProperty(ref _coreIndex, value)) OnPropertyChanged(nameof(CoreIndexText)); }
        }

        public float Temperature
        {
            get => _temperature;
            set { if (SetProperty(ref _temperature, value)) OnPropertyChanged(nameof(TemperatureText)); }
        }

        public float Load
        {
            get => _load;
            set { if (SetProperty(ref _load, value)) OnPropertyChanged(nameof(LoadText)); }
        }

        public float MinTemperature
        {
            get => _minTemperature;
            set { if (SetProperty(ref _minTemperature, value)) OnPropertyChanged(nameof(MinTemperatureText)); }
        }

        public float MaxTemperature
        {
            get => _maxTemperature;
            set { if (SetProperty(ref _maxTemperature, value)) OnPropertyChanged(nameof(MaxTemperatureText)); }
        }

        public float AvgTemperature
        {
            get => _avgTemperature;
            set { if (SetProperty(ref _avgTemperature, value)) OnPropertyChanged(nameof(AvgTemperatureText)); }
        }

        public string CoreIndexText => $"#{_coreIndex}";
        public string TemperatureText => FormatHelper.FormatTemperature(_temperature);
        public string LoadText => FormatHelper.FormatPercent(_load);
        public string MinTemperatureText => !float.IsNaN(_minTemperature) && _minTemperature >= 0 ? $"{(int)_minTemperature}°C" : "--°C";
        public string MaxTemperatureText => !float.IsNaN(_maxTemperature) && _maxTemperature >= 0 ? $"{(int)_maxTemperature}°C" : "--°C";
        public string AvgTemperatureText => !float.IsNaN(_avgTemperature) && _avgTemperature >= 0 ? $"{(int)_avgTemperature}°C" : "--°C";

        public void RecordTemperature(float temperature)
        {
            Temperature = temperature;

            if (temperature < _internalMinTemp) _internalMinTemp = temperature;
            if (temperature > _internalMaxTemp) _internalMaxTemp = temperature;
            _tempSum += temperature;
            _tempCount++;

            MinTemperature = _internalMinTemp;
            MaxTemperature = _internalMaxTemp;
            AvgTemperature = (float)(_tempSum / _tempCount);
        }
    }
}

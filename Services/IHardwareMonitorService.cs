using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using SmartDeployTool.Helpers;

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

    public class GpuInfo : INotifyPropertyChanged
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

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public float Load
        {
            get => _load;
            set { _load = value; OnPropertyChanged(); }
        }

        public float Temperature
        {
            get => _temperature;
            set { _temperature = value; OnPropertyChanged(); }
        }

        public float MemoryUsed
        {
            get => _memoryUsed;
            set { _memoryUsed = value; OnPropertyChanged(); OnPropertyChanged(nameof(MemoryFree)); }
        }

        public float MemoryTotal
        {
            get => _memoryTotal;
            set { _memoryTotal = value; OnPropertyChanged(); OnPropertyChanged(nameof(MemoryFree)); }
        }

        public float MemoryFree => Math.Max(0, _memoryTotal - _memoryUsed);

        public string DriverVersion
        {
            get => _driverVersion;
            set { _driverVersion = value; OnPropertyChanged(); }
        }

        public bool IsDiscrete
        {
            get => _isDiscrete;
            set { _isDiscrete = value; OnPropertyChanged(); }
        }

        public int Index
        {
            get => _index;
            set { _index = value; OnPropertyChanged(); }
        }

        public string DriverDate
        {
            get => _driverDate;
            set { _driverDate = value; OnPropertyChanged(); }
        }

        public string CurrentResolution
        {
            get => _currentResolution;
            set { _currentResolution = value; OnPropertyChanged(); }
        }

        public int CurrentRefreshRate
        {
            get => _currentRefreshRate;
            set { _currentRefreshRate = value; OnPropertyChanged(); }
        }

        public float CoreClock
        {
            get => _coreClock;
            set { _coreClock = value; OnPropertyChanged(); }
        }

        public float MemoryClock
        {
            get => _memoryClock;
            set { _memoryClock = value; OnPropertyChanged(); }
        }

        public float PowerConsumption
        {
            get => _powerConsumption;
            set { _powerConsumption = value; OnPropertyChanged(); }
        }

        public float HotspotTemperature
        {
            get => _hotspotTemperature;
            set { _hotspotTemperature = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class DiskInfo : INotifyPropertyChanged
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

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string Model
        {
            get => _model;
            set { _model = value; OnPropertyChanged(); OnPropertyChanged(nameof(ModelText)); }
        }

        public long TotalSize
        {
            get => _totalSize;
            set { _totalSize = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalSizeText)); }
        }

        public long UsedSize
        {
            get => _usedSize;
            set { _usedSize = value; OnPropertyChanged(); }
        }

        public string SerialNumber
        {
            get => _serialNumber;
            set { _serialNumber = value; OnPropertyChanged(); }
        }

        public string InterfaceType
        {
            get => _interfaceType;
            set { _interfaceType = value; OnPropertyChanged(); }
        }

        public string MediaType
        {
            get => _mediaType;
            set { _mediaType = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsSsd)); OnPropertyChanged(nameof(MediaTypeText)); }
        }

        public string FirmwareRevision
        {
            get => _firmwareRevision;
            set { _firmwareRevision = value; OnPropertyChanged(); }
        }

        public int PartitionCount
        {
            get => _partitionCount;
            set { _partitionCount = value; OnPropertyChanged(); }
        }

        public float Temperature
        {
            get => _temperature;
            set { _temperature = value; OnPropertyChanged(); OnPropertyChanged(nameof(TemperatureText)); }
        }

        public float ReadSpeed
        {
            get => _readSpeed;
            set { _readSpeed = value; OnPropertyChanged(); }
        }

        public float WriteSpeed
        {
            get => _writeSpeed;
            set { _writeSpeed = value; OnPropertyChanged(); }
        }

        public string SmartStatus
        {
            get => _smartStatus;
            set { _smartStatus = value; OnPropertyChanged(); OnPropertyChanged(nameof(SmartStatusColor)); }
        }

        public float? RemainingLife
        {
            get => _remainingLife;
            set { _remainingLife = value; OnPropertyChanged(); OnPropertyChanged(nameof(RemainingLifeText)); }
        }

        public long? PowerOnHours
        {
            get => _powerOnHours;
            set { _powerOnHours = value; OnPropertyChanged(); OnPropertyChanged(nameof(PowerOnHoursText)); }
        }

        public long? TotalWritesGb
        {
            get => _totalWritesGb;
            set { _totalWritesGb = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalWritesText)); }
        }

        public string DeviceId
        {
            get => _deviceId;
            set { _deviceId = value; OnPropertyChanged(); }
        }

        public string PnpDeviceId
        {
            get => _pnpDeviceId;
            set { _pnpDeviceId = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsSsd)); OnPropertyChanged(nameof(MediaTypeText)); }
        }

        public PartitionInfo[] Partitions
        {
            get => _partitions;
            set { _partitions = value; OnPropertyChanged(); }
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

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class PartitionInfo : INotifyPropertyChanged
    {
        private string _driveLetter = string.Empty;
        private string _label = string.Empty;
        private long _totalSize;
        private long _usedSize;
        private long _freeSize;
        private float _usedPercent;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string DriveLetter
        {
            get => _driveLetter;
            set { _driveLetter = value; OnPropertyChanged(); }
        }

        public string Label
        {
            get => _label;
            set { _label = value; OnPropertyChanged(); }
        }

        public long TotalSize
        {
            get => _totalSize;
            set { _totalSize = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalSizeText)); }
        }

        public long UsedSize
        {
            get => _usedSize;
            set { _usedSize = value; OnPropertyChanged(); }
        }

        public long FreeSize
        {
            get => _freeSize;
            set { _freeSize = value; OnPropertyChanged(); OnPropertyChanged(nameof(FreeSizeText)); }
        }

        public float UsedPercent
        {
            get => _usedPercent;
            set { _usedPercent = value; OnPropertyChanged(); }
        }

        public string TotalSizeText => FormatHelper.FormatDiskSize(TotalSize);
        public string UsedSizeText => FormatHelper.FormatDiskSize(UsedSize);
        public string FreeSizeText => FormatHelper.FormatDiskSize(FreeSize);

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class NetworkInfo : INotifyPropertyChanged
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

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string AdapterName
        {
            get => _adapterName;
            set { _adapterName = value; OnPropertyChanged(); }
        }

        public string IpAddress
        {
            get => _ipAddress;
            set { _ipAddress = value; OnPropertyChanged(); }
        }

        public string MacAddress
        {
            get => _macAddress;
            set { _macAddress = value; OnPropertyChanged(); }
        }

        public string SubnetMask
        {
            get => _subnetMask;
            set { _subnetMask = value; OnPropertyChanged(); }
        }

        public string Gateway
        {
            get => _gateway;
            set { _gateway = value; OnPropertyChanged(); }
        }

        public float DownloadSpeed
        {
            get => _downloadSpeed;
            set { _downloadSpeed = value; OnPropertyChanged(); }
        }

        public float UploadSpeed
        {
            get => _uploadSpeed;
            set { _uploadSpeed = value; OnPropertyChanged(); }
        }

        public string DriverVersion
        {
            get => _driverVersion;
            set { _driverVersion = value; OnPropertyChanged(); }
        }

        public long LinkSpeed
        {
            get => _linkSpeed;
            set { _linkSpeed = value; OnPropertyChanged(); OnPropertyChanged(nameof(LinkSpeedText)); }
        }

        public bool DhcpEnabled
        {
            get => _dhcpEnabled;
            set { _dhcpEnabled = value; OnPropertyChanged(); }
        }

        public string DnsServers
        {
            get => _dnsServers;
            set { _dnsServers = value; OnPropertyChanged(); }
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

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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

    public class CpuCoreInfo : INotifyPropertyChanged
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

        public event PropertyChangedEventHandler? PropertyChanged;

        public int CoreIndex
        {
            get => _coreIndex;
            set { _coreIndex = value; OnPropertyChanged(); OnPropertyChanged(nameof(CoreIndexText)); }
        }

        public float Temperature
        {
            get => _temperature;
            set { _temperature = value; OnPropertyChanged(); OnPropertyChanged(nameof(TemperatureText)); }
        }

        public float Load
        {
            get => _load;
            set { _load = value; OnPropertyChanged(); OnPropertyChanged(nameof(LoadText)); }
        }

        public float MinTemperature
        {
            get => _minTemperature;
            set { _minTemperature = value; OnPropertyChanged(); OnPropertyChanged(nameof(MinTemperatureText)); }
        }

        public float MaxTemperature
        {
            get => _maxTemperature;
            set { _maxTemperature = value; OnPropertyChanged(); OnPropertyChanged(nameof(MaxTemperatureText)); }
        }

        public float AvgTemperature
        {
            get => _avgTemperature;
            set { _avgTemperature = value; OnPropertyChanged(); OnPropertyChanged(nameof(AvgTemperatureText)); }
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

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

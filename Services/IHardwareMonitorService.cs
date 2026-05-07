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

        protected void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class DiskInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public long TotalSize { get; set; }
        public long UsedSize { get; set; }
        public PartitionInfo[] Partitions { get; set; } = Array.Empty<PartitionInfo>();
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
    }
}

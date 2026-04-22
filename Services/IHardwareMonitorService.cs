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

    public class GpuInfo
    {
        public string Name { get; set; } = "Unknown GPU";
        public float Load { get; set; }
        public float Temperature { get; set; }
        public float MemoryUsed { get; set; }
        public float MemoryTotal { get; set; }
        public float MemoryFree => Math.Max(0, MemoryTotal - MemoryUsed);
        public string DriverVersion { get; set; } = "";
        public bool IsDiscrete { get; set; }
        public int Index { get; set; }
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

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;

namespace SmartDeployTool.Services
{
    public partial class HardwareMonitorService : IHardwareMonitorService
    {
        [System.Diagnostics.Conditional("DEBUG")]
        private static void LogDebug(string message) => System.Diagnostics.Debug.WriteLine(message);

        private Computer? _computer;

        private NetworkInfo[] _networks = Array.Empty<NetworkInfo>();
        private readonly ConcurrentDictionary<string, NetworkStats> _networkStats = new();
        private DateTime _lastNetworkUpdate = DateTime.Now;

        private DiskInfo[] _disks = Array.Empty<DiskInfo>();

        public string CpuName { get; private set; } = "Unknown CPU";
        public float CpuLoad { get; private set; }
        public float CpuTemperature { get; private set; }
        public float CpuFrequency { get; private set; }

        private GpuInfo[] _gpus = Array.Empty<GpuInfo>();
        public GpuInfo[] Gpus => _gpus;
        public int GpuCount => _gpus.Length;
        private int _currentGpuIndex;
        public int CurrentGpuIndex => _currentGpuIndex;

        public void SwitchGpu(int index)
        {
            if (index >= 0 && index < _gpus.Length)
            {
                _currentGpuIndex = index;
            }
        }

        public string GpuName => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].Name : "Unknown GPU";
        public float GpuLoad => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].Load : 0;
        public float GpuTemperature => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].Temperature : 0;
        public float GpuMemoryUsed => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].MemoryUsed : 0;
        public float GpuMemoryTotal => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].MemoryTotal : 0;
        public float GpuMemoryFree => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].MemoryFree : 0;
        public string GpuDriverVersion => _gpus.Length > _currentGpuIndex ? _gpus[_currentGpuIndex].DriverVersion : "";

        public float MemoryLoad { get; private set; }
        public float MemoryAvailable { get; private set; }
        public float MemoryTotal { get; private set; }
        public string MemoryInfo { get; private set; } = "内存";

        public float CpuFanSpeed { get; private set; }
        public float GpuFanSpeed { get; private set; }

        public DiskInfo[] Disks => _disks;
        public NetworkInfo[] Networks => _networks;
        public string OsName { get; private set; } = "Unknown OS";
        public string OsVersion { get; private set; } = "";
        public string OsInstallDate { get; private set; } = "";
        public bool WindowsActivated { get; private set; }
        public bool OfficeInstalled { get; private set; }
        public bool OfficeActivated { get; private set; }

        public string MotherboardName { get; private set; } = "Unknown";
        public string BiosVersion { get; private set; } = "Unknown";
        public string CpuId { get; private set; } = "";
        public int CpuCoreCount { get; private set; }
        public int CpuThreadCount { get; private set; }
        public string OsArchitecture { get; private set; } = "";
        public string SystemUptime { get; private set; } = "";

        private RamStickInfo[] _ramSticks = Array.Empty<RamStickInfo>();
        public RamStickInfo[] RamSticks => _ramSticks;

        private AudioDeviceInfo[] _audioDevices = Array.Empty<AudioDeviceInfo>();
        public AudioDeviceInfo[] AudioDevices => _audioDevices;

        private MonitorInfo[] _monitors = Array.Empty<MonitorInfo>();
        public MonitorInfo[] Monitors => _monitors;

        public string MachineName { get; private set; } = Environment.MachineName;
        public string UserName { get; private set; } = Environment.UserName;
        public string MonitorDebugInfo { get; private set; } = "";

        public async Task InitializeAsync()
        {
            MonitorDebugInfo = "初始化中...";

            GetCpuNameFromWmi();
            GetGpuNameFromWmi();
            GetMemoryInfo();

            var tasks = new List<Task>
            {
                Task.Run(() => InitializeHardwareMonitor()),
                Task.Run(() => GetOsInfo()),
                Task.Run(() => GetActivationStatus()),
                Task.Run(() => GetDiskInfo()),
                Task.Run(() => GetNetworkInfo()),
                Task.Run(() => GetMotherboardInfo()),
                Task.Run(() => GetRamStickInfo()),
                Task.Run(() => GetAudioDeviceInfo()),
                Task.Run(() => GetMonitorInfo())
            };

            await Task.WhenAll(tasks);
        }

        public void Update()
        {
            UpdateHardwareSensors();
            UpdateNetworkSpeed();
            UpdateUptime();
        }

        public void Dispose()
        {
            try
            {
                _computer?.Close();
                (_computer as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                LogDebug($"[LHM] 关闭硬件监控失败: {ex.Message}");
            }
        }

        private void InitializeHardwareMonitor()
        {
            try
            {
                MonitorDebugInfo = "正在打开硬件监控...";
                LogDebug("[LHM] 开始初始化硬件监控");

                _computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = true,
                    IsMemoryEnabled = true,
                    IsMotherboardEnabled = true,
                    IsControllerEnabled = true,
                    IsNetworkEnabled = true,
                    IsStorageEnabled = true
                };

                _computer.Open();

                var hardwareCount = _computer.Hardware.Count;
                LogDebug($"[LHM] Computer opened, hardware count: {hardwareCount}");

                var debugInfo = $"硬件数量: {hardwareCount}";

                foreach (var hardware in _computer.Hardware)
                {
                    hardware.Update();

                    LogDebug($"[LHM] Hardware: {hardware.HardwareType} - {hardware.Name}");
                    debugInfo += $"\n{hardware.HardwareType}: {hardware.Name}";

                    foreach (var subHardware in hardware.SubHardware)
                    {
                        subHardware.Update();
                        LogDebug($"[LHM]   SubHardware: {subHardware.Name}");
                    }

                    foreach (var sensor in hardware.Sensors)
                    {
                        LogDebug($"[LHM]   Sensor: {sensor.SensorType} - {sensor.Name} = {sensor.Value}");
                    }
                }

                MonitorDebugInfo = debugInfo;
            }
            catch (Exception ex)
            {
                var errorMsg = $"初始化错误: {ex.Message}";
                LogDebug($"[LHM] {errorMsg}");
                LogDebug($"[LHM] 堆栈: {ex.StackTrace}");
                MonitorDebugInfo = errorMsg;
            }
        }

        private void UpdateHardwareSensors()
        {
            if (_computer == null) return;

            try
            {
                foreach (var hardware in _computer.Hardware)
                {
                    hardware.Update();

                    switch (hardware.HardwareType)
                    {
                        case HardwareType.Cpu:
                            UpdateCpuSensors(hardware);
                            break;
                        case HardwareType.GpuNvidia:
                        case HardwareType.GpuAmd:
                        case HardwareType.GpuIntel:
                            UpdateGpuSensors(hardware);
                            break;
                        case HardwareType.Memory:
                            UpdateMemorySensors(hardware);
                            break;
                        case HardwareType.Motherboard:
                            UpdateMotherboardSensors(hardware);
                            break;
                    }

                    foreach (var subHardware in hardware.SubHardware)
                    {
                        subHardware.Update();
                        if (subHardware.HardwareType == HardwareType.SuperIO)
                        {
                            UpdateSuperIOSensors(subHardware);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Update] 传感器更新错误: {ex.Message}");
            }
        }

        private class NetworkStats
        {
            public long LastBytesReceived { get; set; }
            public long LastBytesSent { get; set; }
            public DateTime LastUpdate { get; set; }
        }
    }
}

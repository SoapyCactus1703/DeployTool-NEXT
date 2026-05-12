using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    /// <summary>
    /// 硬件监控服务，基于 LibreHardwareMonitor 实现。
    ///
    /// [Partial Class 文件结构]
    /// 本类通过 partial class 拆分为以下文件，按职责组织：
    ///   - HardwareMonitorService.cs              — 核心字段、属性、初始化、Update、Dispose
    ///   - HardwareMonitorService.Sensors.cs      — LHM 传感器数据更新（CPU/GPU/Memory/Storage/SuperIO）
    ///   - HardwareMonitorService.Wmi.cs          — WMI 查询基础设施
    ///   - HardwareMonitorService.Wmi.CpuGpu.cs   — WMI 查询：CPU/GPU 静态信息
    ///   - HardwareMonitorService.Wmi.Storage.cs  — WMI 查询：磁盘/分区信息
    ///   - HardwareMonitorService.Wmi.OsSystem.cs — WMI 查询：操作系统/激活状态
    ///   - HardwareMonitorService.Wmi.SystemInfo.cs — WMI 查询：主板/BIOS/内存条/音频/显示器等
    ///
    /// [不拆分接口的原因] 详见 IHardwareMonitorService 的 XML 文档注释。
    ///
    /// [线程同步策略] 本类被定时器线程（Update）和 UI 线程（属性读取）并发访问，
    /// 按数据类型使用不同同步机制，兼顾正确性与性能：
    ///   - volatile：string/bool 字段 — 不可变引用类型，仅保证引用可见性，开销最低
    ///   - Interlocked：float 字段 — 32位平台上 float 非原子类型，需原子读写
    ///   - Volatile.Read/Write：int 字段 — int 本身原子，仅需内存屏障保证可见性
    ///   - lock：数组字段 — 数组引用替换和内容遍历需互斥保护，防止读到不一致状态
    ///     _sensorLock 保护 CPU/GPU/磁盘/内存条/音频/显示器数组
    ///     _networkLock 独立保护网络数组，避免与传感器数据竞争
    /// </summary>
    [SupportedOSPlatform("windows")]
    public partial class HardwareMonitorService : IHardwareMonitorService
    {
        [System.Diagnostics.Conditional("DEBUG")]
        private static void LogDebug(string message) => System.Diagnostics.Debug.WriteLine(message);

        private readonly IAppConfigProvider _appConfigProvider;
        private readonly ILogService _logService;
        private Computer? _computer;

        private NetworkInfo[] _networks = Array.Empty<NetworkInfo>();
        private readonly ConcurrentDictionary<string, NetworkStats> _networkStats = new();
        private DateTime _lastNetworkUpdate = DateTime.Now;

        private DiskInfo[] _disks = Array.Empty<DiskInfo>();

        private readonly object _sensorLock = new();
        private readonly object _networkLock = new();

        public HardwareMonitorService(IAppConfigProvider appConfigProvider, ILogService logService)
        {
            _appConfigProvider = appConfigProvider;
            _logService = logService;
        }

        private volatile string _cpuName = "Unknown CPU";
        public string CpuName => _cpuName;

        private float _cpuLoad;
        public float CpuLoad => Interlocked.CompareExchange(ref _cpuLoad, 0, 0);

        private float _cpuTemperature;
        public float CpuTemperature => Interlocked.CompareExchange(ref _cpuTemperature, 0, 0);

        private float _cpuFrequency;
        public float CpuFrequency => Interlocked.CompareExchange(ref _cpuFrequency, 0, 0);

        private int _cpuL2CacheSize;
        public int CpuL2CacheSize => Volatile.Read(ref _cpuL2CacheSize);

        private int _cpuL3CacheSize;
        public int CpuL3CacheSize => Volatile.Read(ref _cpuL3CacheSize);

        private volatile string _cpuManufacturer = "";
        public string CpuManufacturer => _cpuManufacturer;

        private volatile string _cpuSocket = "";
        public string CpuSocket => _cpuSocket;

        private float _cpuVoltage;
        public float CpuVoltage => Interlocked.CompareExchange(ref _cpuVoltage, 0, 0);

        private float _cpuPower;
        public float CpuPower => Interlocked.CompareExchange(ref _cpuPower, 0, 0);

        private volatile string _cpuStepping = "";
        public string CpuStepping => _cpuStepping;

        private volatile string _cpuRevision = "";
        public string CpuRevision => _cpuRevision;

        private volatile string _cpuProcess = "";
        public string CpuProcess => _cpuProcess;

        private volatile string _cpuTdp = "";
        public string CpuTdp => _cpuTdp;

        private CpuCoreInfo[] _cpuCores = Array.Empty<CpuCoreInfo>();
        public CpuCoreInfo[] CpuCores { get { lock (_sensorLock) return _cpuCores; } }

        private GpuInfo[] _gpus = Array.Empty<GpuInfo>();
        public GpuInfo[] Gpus { get { lock (_sensorLock) return _gpus; } }
        public int GpuCount { get { lock (_sensorLock) return _gpus.Length; } }
        private int _currentGpuIndex;
        public int CurrentGpuIndex => Volatile.Read(ref _currentGpuIndex);

        public void SwitchGpu(int index)
        {
            lock (_sensorLock)
            {
                if (index >= 0 && index < _gpus.Length)
                {
                    Volatile.Write(ref _currentGpuIndex, index);
                }
            }
        }

        private GpuInfo? GetCurrentGpu()
        {
            lock (_sensorLock)
            {
                int idx = _currentGpuIndex;
                return idx >= 0 && idx < _gpus.Length ? _gpus[idx] : null;
            }
        }

        public string GpuName => GetCurrentGpu()?.Name ?? "Unknown GPU";
        public float GpuLoad => GetCurrentGpu()?.Load ?? 0;
        public float GpuTemperature => GetCurrentGpu()?.Temperature ?? 0;
        public float GpuMemoryUsed => GetCurrentGpu()?.MemoryUsed ?? 0;
        public float GpuMemoryTotal => GetCurrentGpu()?.MemoryTotal ?? 0;
        public float GpuMemoryFree => GetCurrentGpu()?.MemoryFree ?? 0;
        public string GpuDriverVersion => GetCurrentGpu()?.DriverVersion ?? "";

        private float _memoryLoad;
        public float MemoryLoad => Interlocked.CompareExchange(ref _memoryLoad, 0, 0);

        private float _memoryAvailable;
        public float MemoryAvailable => Interlocked.CompareExchange(ref _memoryAvailable, 0, 0);

        private float _memoryTotal;
        public float MemoryTotal => Interlocked.CompareExchange(ref _memoryTotal, 0, 0);

        private volatile string _memoryInfo = "内存";
        public string MemoryInfo => _memoryInfo;

        private float _cpuFanSpeed;
        public float CpuFanSpeed => Interlocked.CompareExchange(ref _cpuFanSpeed, 0, 0);

        private float _gpuFanSpeed;
        public float GpuFanSpeed => Interlocked.CompareExchange(ref _gpuFanSpeed, 0, 0);

        public DiskInfo[] Disks { get { lock (_sensorLock) return _disks; } }
        public NetworkInfo[] Networks { get { lock (_networkLock) return _networks; } }

        private volatile string _osName = "Unknown OS";
        public string OsName => _osName;

        private volatile string _osVersion = "";
        public string OsVersion => _osVersion;

        private volatile string _osInstallDate = "";
        public string OsInstallDate => _osInstallDate;

        private volatile bool _windowsActivated;
        public bool WindowsActivated => _windowsActivated;

        private volatile bool _officeInstalled;
        public bool OfficeInstalled => _officeInstalled;

        private volatile bool _officeActivated;
        public bool OfficeActivated => _officeActivated;

        private volatile string _motherboardName = "Unknown";
        public string MotherboardName => _motherboardName;

        private volatile string _biosVersion = "Unknown";
        public string BiosVersion => _biosVersion;

        private volatile string _biosManufacturer = "";
        public string BiosManufacturer => _biosManufacturer;

        private volatile string _biosDate = "";
        public string BiosDate => _biosDate;

        private volatile string _computerModel = "";
        public string ComputerModel => _computerModel;

        private volatile string _computerManufacturer = "";
        public string ComputerManufacturer => _computerManufacturer;

        private volatile string _cpuId = "";
        public string CpuId => _cpuId;

        private int _cpuCoreCount;
        public int CpuCoreCount => Volatile.Read(ref _cpuCoreCount);

        private int _cpuThreadCount;
        public int CpuThreadCount => Volatile.Read(ref _cpuThreadCount);

        private volatile string _osArchitecture = "";
        public string OsArchitecture => _osArchitecture;

        private volatile string _systemUptime = "";
        public string SystemUptime => _systemUptime;

        private RamStickInfo[] _ramSticks = Array.Empty<RamStickInfo>();
        public RamStickInfo[] RamSticks { get { lock (_sensorLock) return _ramSticks; } }

        private AudioDeviceInfo[] _audioDevices = Array.Empty<AudioDeviceInfo>();
        public AudioDeviceInfo[] AudioDevices { get { lock (_sensorLock) return _audioDevices; } }

        private MonitorInfo[] _monitors = Array.Empty<MonitorInfo>();
        public MonitorInfo[] Monitors { get { lock (_sensorLock) return _monitors; } }

        private volatile string _machineName = Environment.MachineName;
        public string MachineName => _machineName;

        private volatile string _userName = Environment.UserName;
        public string UserName => _userName;

        private volatile string _monitorDebugInfo = "";
        public string MonitorDebugInfo => _monitorDebugInfo;

        private volatile string _dotNetVersion = "";
        public string DotNetVersion => _dotNetVersion;

        private volatile string _secureBootStatus = "";
        public string SecureBootStatus => _secureBootStatus;

        private volatile string _biosMode = "";
        public string BiosMode => _biosMode;

        private volatile string _powerPlan = "";
        public string PowerPlan => _powerPlan;

        private volatile string _virtualMemoryTotal = "";
        public string VirtualMemoryTotal => _virtualMemoryTotal;

        public async Task InitializeAsync()
        {
            _monitorDebugInfo = "初始化中...";

            GetCpuNameFromWmi();
            GetCpuDetailsFromWmi();
            GetGpuNameFromWmi();
            GetMemoryInfo();
            UpdateUptime();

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
                Task.Run(() => GetMonitorInfo()),
                Task.Run(() => GetSystemExtraInfo())
            };

            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        private int _uptimeUpdateCounter;

        public void Update()
        {
            lock (_sensorLock)
            {
                UpdateHardwareSensors();
            }

            lock (_networkLock)
            {
                UpdateNetworkSpeed();
            }

            _uptimeUpdateCounter++;
            if (_uptimeUpdateCounter >= _appConfigProvider.UptimeUpdateIntervalSeconds)
            {
                UpdateUptime();
                _uptimeUpdateCounter = 0;
            }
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
                _monitorDebugInfo = "正在打开硬件监控...";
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

                _monitorDebugInfo = debugInfo;
            }
            catch (Exception ex)
            {
                var errorMsg = $"初始化错误: {ex.Message}";
                LogDebug($"[LHM] {errorMsg}");
                LogDebug($"[LHM] 堆栈: {ex.StackTrace}");
                _monitorDebugInfo = errorMsg;
            }
        }

        /// <summary>
        /// 更新所有硬件传感器数据。
        /// LHM 的 Computer 对象在初始化时已启用全部硬件类型，每次 Update 都会遍历所有 Hardware，
        /// 因此无法按需只更新 CPU 或 GPU，拆分接口也不会减少数据获取开销。
        /// </summary>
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
                        case HardwareType.Storage:
                            UpdateStorageSensors(hardware);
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

        protected static ushort ReadMemoryType(ManagementObject obj, ILogService logService)
        {
            var memType = (ushort)0;
            try { memType = obj["SMBIOSMemoryType"] != null ? Convert.ToUInt16(obj["SMBIOSMemoryType"]) : (ushort)0; }
            catch (Exception ex) { logService.LogDiagnostic($"[WMI] SMBIOSMemoryType读取失败: {ex.Message}"); }
            if (memType == 0)
                memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : (ushort)0;
            return memType;
        }

        protected static (string Resolution, int RefreshRate) ReadResolutionInfo(ManagementObject obj)
        {
            var hRes = obj["CurrentHorizontalResolution"];
            var vRes = obj["CurrentVerticalResolution"];
            var refresh = obj["CurrentRefreshRate"];
            var resolution = (hRes != null && vRes != null) ? $"{hRes}×{vRes}" : "";
            var refreshRate = refresh != null ? Convert.ToInt32(refresh) : 0;
            return (resolution, refreshRate);
        }

        protected static string FormatCapacity(double capacityGB)
        {
            return capacityGB >= 1024 ? $"{capacityGB / 1024:F1} TB" : $"{capacityGB:F0} GB";
        }
    }
}

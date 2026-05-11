using System;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    /// <summary>
    /// 硬件监控服务接口。
    ///
    /// [设计决策] 为什么不将此接口拆分为 ICpuInfoProvider、IGpuInfoProvider 等细粒度接口：
    ///
    /// 1. LibreHardwareMonitor 的数据获取是全量遍历模式：UpdateHardwareSensors() 每次调用
    ///    foreach(var hardware in _computer.Hardware) 遍历所有硬件，Computer 对象在初始化时
    ///    已将 CPU/GPU/Memory/Motherboard/Storage/Network 全部启用，无论消费者只需要 CPU 还是 GPU，
    ///    底层都会拉取全部数据，拆分接口不会减少任何数据获取开销。
    ///
    ///    换言之，LibreHardwareMonitor 的底层逻辑是"调用即全量遍历"，不存在按需获取的能力。
    ///    本接口的 50+ 属性实质上扮演的是"数据筛选层"的角色——从底层全量数据中暴露出
    ///    上层需要使用的子集，而非"按需拉取"的提供者。拆分接口只是将同一份全量数据
    ///    划分到不同的"筛选窗口"，并不会改变底层全量遍历的事实。
    ///
    /// 2. 当前只有一个定时轮询消费者（HardwareUpdateService），所有 ViewModel 通过同一个
    ///    IHardwareMonitorService 实例读取数据，拆分接口只会增加 DI 注册复杂度。
    ///
    /// 3. 实现层已通过 partial class 拆分为 7 个文件（Sensors、Wmi.CpuGpu、Wmi.Storage 等），
    ///    代码组织已足够清晰，无需在接口层额外拆分。
    ///
    /// 4. 如果未来需要按需订阅，更合理的做法是在 HardwareMonitorService 层面实现
    ///    增量更新或事件通知机制，而非拆分接口。
    /// </summary>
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
}

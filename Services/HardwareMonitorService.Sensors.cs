using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading;
using LibreHardwareMonitor.Hardware;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class HardwareMonitorService
    {
        private static float GetFirstSensorValue(IHardware hardware, SensorType sensorType)
        {
            var sensor = hardware.Sensors.FirstOrDefault(s => s.SensorType == sensorType && s.Value.HasValue);
            return sensor?.Value ?? 0;
        }

        private void UpdateCpuSensors(IHardware hardware)
        {
            var temperatures = new List<float>();
            var clocks = new List<float>();
            var coreLoads = new List<float>();
            int cpuLoadPriority = 0;
            int cpuTempPriority = 0;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        {
                            int priority = 0;
                            var name = sensor.Name;
                            var nameLower = name.ToLower();

                            if (name == "CPU Total") priority = 5;
                            else if (name == "Total") priority = 4;
                            else if (nameLower.Contains("total") && !nameLower.Contains("core")) priority = 3;

                            if (priority > cpuLoadPriority)
                            {
                                Interlocked.Exchange(ref _cpuLoad, sensor.Value.Value);
                                cpuLoadPriority = priority;
                            }

                            if (nameLower.Contains("core #") || nameLower.Contains("cpu core"))
                            {
                                coreLoads.Add(sensor.Value.Value);
                            }
                        }
                        break;

                    case SensorType.Temperature:
                        temperatures.Add(sensor.Value.Value);
                        {
                            var name = sensor.Name.ToLower();
                            int priority = 0;
                            bool isIndividualCore = name.Contains("core #");

                            if (name.Contains("package")) priority = 5;
                            else if (name.Contains("tdie")) priority = 4;
                            else if (name.Contains("average")) priority = 3;
                            else if (name.Contains("tctl")) priority = 2;
                            else if (!isIndividualCore && (name.Contains("cpu") || name.Contains("core"))) priority = 1;

                            if (priority > cpuTempPriority)
                            {
                                Interlocked.Exchange(ref _cpuTemperature, sensor.Value.Value);
                                cpuTempPriority = priority;
                            }
                        }
                        break;

                    case SensorType.Clock:
                        if (sensor.Name != "Bus Speed")
                        {
                            clocks.Add(sensor.Value.Value);
                        }
                        break;

                    case SensorType.Fan:
                        if (sensor.Name.Contains("CPU") || sensor.Name.Contains("Fan") || _cpuFanSpeed == 0)
                        {
                            Interlocked.Exchange(ref _cpuFanSpeed, sensor.Value.Value);
                        }
                        break;
                }
            }

            if (cpuLoadPriority == 0)
            {
                if (coreLoads.Count > 0)
                {
                    Interlocked.Exchange(ref _cpuLoad, coreLoads.Average());
                }
                else
                {
                    var fallback = GetFirstSensorValue(hardware, SensorType.Load);
                    if (fallback > 0) Interlocked.Exchange(ref _cpuLoad, fallback);
                }
            }

            if (cpuTempPriority == 0 && temperatures.Count > 0)
            {
                Interlocked.Exchange(ref _cpuTemperature, temperatures.Max());
            }

            if (clocks.Count > 0)
            {
                Interlocked.Exchange(ref _cpuFrequency, clocks.Max());
            }
        }

        private void UpdateGpuSensors(IHardware hardware)
        {
            float memUsed = 0;
            int gpuLoadPriority = 0;
            int gpuTempPriority = 0;
            float load = 0, temp = 0;
            float coreClock = 0, memoryClock = 0, power = 0, hotspotTemp = 0;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        {
                            int priority = 0;
                            var name = sensor.Name.ToLower();

                            if (sensor.Name == "GPU Core") priority = 4;
                            else if (sensor.Name == "D3D 3D") priority = 3;
                            else if (name.Contains("core") && !name.Contains("memory") && !name.Contains("bus")) priority = 2;
                            else if (name.Contains("3d") || name.Contains("compute")) priority = 1;

                            if (priority > gpuLoadPriority)
                            {
                                load = sensor.Value.Value;
                                gpuLoadPriority = priority;
                            }
                        }
                        break;

                    case SensorType.Temperature:
                        {
                            int priority = 0;
                            var name = sensor.Name.ToLower();

                            if (sensor.Name == "GPU Core") priority = 4;
                            else if (name.Contains("core") && !name.Contains("hotspot") && !name.Contains("memory")) priority = 3;
                            else if (name.Contains("gpu") && !name.Contains("hotspot") && !name.Contains("memory")) priority = 2;

                            if (priority > gpuTempPriority)
                            {
                                temp = sensor.Value.Value;
                                gpuTempPriority = priority;
                            }

                            if (name.Contains("hotspot"))
                            {
                                hotspotTemp = sensor.Value.Value;
                            }
                        }
                        break;

                    case SensorType.SmallData:
                        if (sensor.Name.Contains("Used") ||
                            sensor.Name.Contains("Memory") ||
                            sensor.Name.Contains("Dedicated"))
                        {
                            memUsed = sensor.Value.Value / 1024f;
                        }
                        break;
                    case SensorType.Data:
                        if (sensor.Name.Contains("Used") ||
                            sensor.Name.Contains("Memory") ||
                            sensor.Name.Contains("Dedicated"))
                        {
                            memUsed = sensor.Value.Value;
                        }
                        break;

                    case SensorType.Clock:
                        {
                            var name = sensor.Name.ToLower();
                            if (name.Contains("core") && !name.Contains("memory") && !name.Contains("shader"))
                                coreClock = sensor.Value.Value;
                            else if (name.Contains("memory") || name.Contains("vram"))
                                memoryClock = sensor.Value.Value;
                        }
                        break;

                    case SensorType.Power:
                        {
                            var name = sensor.Name.ToLower();
                            if (name.Contains("package") || name.Contains("total") || name.Contains("gpu"))
                                power = sensor.Value.Value;
                        }
                        break;

                    case SensorType.Fan:
                        if (sensor.Name.Contains("GPU") || sensor.Name.Contains("Fan") || _gpuFanSpeed == 0)
                        {
                            Interlocked.Exchange(ref _gpuFanSpeed, sensor.Value.Value);
                        }
                        break;
                }
            }

            if (gpuLoadPriority == 0)
            {
                var fallback = GetFirstSensorValue(hardware, SensorType.Load);
                if (fallback > 0) load = fallback;
            }

            if (gpuTempPriority == 0)
            {
                var fallback = GetFirstSensorValue(hardware, SensorType.Temperature);
                if (fallback > 0) temp = fallback;
            }

            var gpuInfo = FindMatchingGpu(hardware);
            if (gpuInfo != null)
            {
                gpuInfo.Load = load;
                gpuInfo.Temperature = temp;
                gpuInfo.MemoryUsed = memUsed;
                gpuInfo.CoreClock = coreClock;
                gpuInfo.MemoryClock = memoryClock;
                gpuInfo.PowerConsumption = power;
                gpuInfo.HotspotTemperature = hotspotTemp;
            }
        }

        private GpuInfo? FindMatchingGpu(IHardware hardware)
        {
            lock (_sensorLock)
            {
                foreach (var g in _gpus)
                {
                    if (hardware.Name.IndexOf(g.Name.Split(' ')[0], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return g;
                    }
                }
                return null;
            }
        }

        private void UpdateMemorySensors(IHardware hardware)
        {
            bool hasLoadValue = false;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        if (sensor.Name == "Memory")
                        {
                            Interlocked.Exchange(ref _memoryLoad, sensor.Value.Value);
                            hasLoadValue = true;
                        }
                        break;

                    case SensorType.Data:
                        if (sensor.Name.Contains("Available") || sensor.Name.Contains("Free"))
                        {
                            Interlocked.Exchange(ref _memoryAvailable, sensor.Value.Value);
                        }
                        break;
                }
            }

            if (!hasLoadValue)
            {
                var fallback = GetFirstSensorValue(hardware, SensorType.Load);
                if (fallback > 0) Interlocked.Exchange(ref _memoryLoad, fallback);
            }
        }

        private void UpdateMotherboardSensors(IHardware hardware)
        {
        }

        private void UpdateStorageSensors(IHardware hardware)
        {
            try
            {
                var diskName = hardware.Name;
                DiskInfo? matchedDisk = null;

                lock (_sensorLock)
                {
                    foreach (var disk in _disks)
                    {
                        if (diskName.IndexOf(disk.Model, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            disk.Model.IndexOf(diskName, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            matchedDisk = disk;
                            break;
                        }
                    }

                    if (matchedDisk == null)
                    {
                        var modelParts = diskName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (modelParts.Length > 0)
                        {
                            foreach (var disk in _disks)
                            {
                                foreach (var part in modelParts)
                                {
                                    if (part.Length >= 3 && disk.Model.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        matchedDisk = disk;
                                        break;
                                    }
                                }
                                if (matchedDisk != null) break;
                            }
                        }
                    }
                }

                if (matchedDisk == null) return;

                foreach (var sensor in hardware.Sensors)
                {
                    if (!sensor.Value.HasValue) continue;

                    switch (sensor.SensorType)
                    {
                        case SensorType.Temperature:
                            matchedDisk.Temperature = sensor.Value.Value;
                            break;

                        case SensorType.Throughput:
                            {
                                var name = sensor.Name.ToLower();
                                if (name.Contains("read"))
                                    matchedDisk.ReadSpeed = sensor.Value.Value;
                                else if (name.Contains("write"))
                                    matchedDisk.WriteSpeed = sensor.Value.Value;
                            }
                            break;

                        case SensorType.Data:
                            {
                                var name = sensor.Name.ToLower();
                                if (name.Contains("write") && name.Contains("total"))
                                {
                                    var gb = sensor.Value.Value;
                                    matchedDisk.TotalWritesGb = (long)gb;
                                }
                            }
                            break;

                        case SensorType.Load:
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Storage] 更新存储传感器失败: {ex.Message}");
            }
        }

        private void UpdateSuperIOSensors(IHardware hardware)
        {
            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                if (sensor.SensorType == SensorType.Temperature && Interlocked.CompareExchange(ref _cpuTemperature, 0, 0) == 0)
                {
                    if (sensor.Name.Contains("CPU") || sensor.Name.Contains("Core"))
                    {
                        Interlocked.Exchange(ref _cpuTemperature, sensor.Value.Value);
                    }
                }

                if (sensor.SensorType == SensorType.Fan)
                {
                    var name = sensor.Name.ToLower();
                    var value = sensor.Value.Value;

                    if (name.Contains("cpu") || name.Contains("fan #1") || name.Contains("fan1") || name.Contains("fan 1"))
                    {
                        Interlocked.Exchange(ref _cpuFanSpeed, value);
                    }
                    else if (name.Contains("gpu") || name.Contains("fan #2") || name.Contains("fan2") || name.Contains("fan 2"))
                    {
                        Interlocked.Exchange(ref _gpuFanSpeed, value);
                    }
                    else
                    {
                        if (Interlocked.CompareExchange(ref _cpuFanSpeed, 0, 0) == 0)
                        {
                            Interlocked.Exchange(ref _cpuFanSpeed, value);
                        }
                        else if (Interlocked.CompareExchange(ref _gpuFanSpeed, 0, 0) == 0)
                        {
                            Interlocked.Exchange(ref _gpuFanSpeed, value);
                        }
                    }
                }
            }
        }
    }
}

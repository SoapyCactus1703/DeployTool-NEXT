using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading;
using LibreHardwareMonitor.Hardware;
using SmartDeployTool.Models;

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

        private static int ParseCoreIndex(string sensorName)
        {
            var match = System.Text.RegularExpressions.Regex.Match(sensorName, @"#(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int index))
                return index;
            return -1;
        }

        private void UpdateCpuSensors(IHardware hardware)
        {
            var temperatures = new List<float>();
            var clocks = new List<float>();
            var coreLoads = new List<float>();
            int cpuLoadPriority = 0;
            int cpuTempPriority = 0;

            var coreTemperatures = new Dictionary<int, float>();
            var coreLoadsMap = new Dictionary<int, float>();
            float cpuPower = 0;
            int cpuPowerPriority = 0;
            float cpuVoltage = 0;
            int cpuVoltagePriority = 0;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        UpdateCpuLoadSensor(sensor, ref cpuLoadPriority, coreLoads, coreLoadsMap);
                        break;

                    case SensorType.Temperature:
                        UpdattpuTemperatureSensor(sensor, ref cpuTempPriority, temperatures, coreTemperatures);
                        break;

                    case SensorType.Clock:
                        ProcessCpuClockSensor(sensor, clocks);
                        break;

                    case SensorType.Fan:
                        if (sensor.Name.Contains("CPU") || sensor.Name.Contains("Fan") || _cpuFanSpeed == 0)
                        {
                            Interlocked.Exchange(ref _cpuFanSpeed, sensor.Value.Value);
                        }
                        break;

                    case SensorType.Power:
                        ProcessCpuPowerSensor(sensor, ref cpuPower, ref cpuPowerPriority);
                        break;

                    case SensorType.Voltage:
                        ProcessCpuVoltageSensor(sensor, ref cpuVoltage, ref cpuVoltagePriority);
                        break;
                }
            }

            ApplyCpuSensorResults(hardware, cpuLoadPriority, cpuTempPriority, temperatures, clocks, coreLoads, coreTemperatures, coreLoadsMap, cpuPower, cpuVoltage);
        }

        private void ApplyCpuSensorResults(
            IHardware hardware,
            int cpuLoadPriority, int cpuTempPriority,
            List<float> temperatures, List<float> clocks, List<float> coreLoads,
            Dictionary<int, float> coreTemperatures, Dictionary<int, float> coreLoadsMap,
            float cpuPower, float cpuVoltage)
        {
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

            if (cpuPower > 0) Interlocked.Exchange(ref _cpuPower, cpuPower);
            if (cpuVoltage > 0) Interlocked.Exchange(ref _cpuVoltage, cpuVoltage);

            UpdateCpuCoreInfo(coreTemperatures, coreLoadsMap);
        }

        private void UpdateCpuLoadSensor(ISensor sensor, ref int cpuLoadPriority, List<float> coreLoads, Dictionary<int, float> coreLoadsMap)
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

                var coreIdx = ParseCoreIndex(name);
                if (coreIdx >= 0 && !nameLower.Contains("total"))
                {
                    coreLoadsMap[coreIdx] = sensor.Value.Value;
                }
            }
        }

        private void UpdattpuTemperatureSensor(ISensor sensor, ref int cpuTempPriority, List<float> temperatures, Dictionary<int, float> coreTemperatures)
        {
            temperatures.Add(sensor.Value.Value);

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

            if (isIndividualCore)
            {
                var coreIdx = ParseCoreIndex(sensor.Name);
                if (coreIdx >= 0)
                {
                    coreTemperatures[coreIdx] = sensor.Value.Value;
                }
            }
        }

        private void ProcessCpuClockSensor(ISensor sensor, List<float> clocks)
        {
            if (sensor.Name != "Bus Speed")
            {
                clocks.Add(sensor.Value.Value);
            }
        }

        private void ProcessCpuPowerSensor(ISensor sensor, ref float cpuPower, ref int cpuPowerPriority)
        {
            var name = sensor.Name.ToLower();
            int priority = 0;
            if (name.Contains("package") && name.Contains("cpu")) priority = 4;
            else if (name.Contains("package") || name.Contains("total")) priority = 3;
            else if (name.Contains("cores") || name.Contains("core")) priority = 2;
            else if (name.Contains("cpu") || name.Contains("soc")) priority = 1;

            if (priority > cpuPowerPriority && sensor.Value.Value > 0)
            {
                cpuPower = sensor.Value.Value;
                cpuPowerPriority = priority;
            }
        }

        private void ProcessCpuVoltageSensor(ISensor sensor, ref float cpuVoltage, ref int cpuVoltagePriority)
        {
            var name = sensor.Name.ToLower();
            int priority = 0;
            if (name.Contains("vid")) priority = 4;
            else if (name == "cpu core" || name == "core (vid)") priority = 3;
            else if (name.Contains("core") && !name.Contains("memory") && !name.Contains("soc") && !name.Contains("cache")) priority = 2;
            else if (name.Contains("cpu") && !name.Contains("memory") && !name.Contains("soc")) priority = 1;

            if (priority > cpuVoltagePriority && sensor.Value.Value > 0 && sensor.Value.Value < 3)
            {
                cpuVoltage = sensor.Value.Value;
                cpuVoltagePriority = priority;
            }
        }

        private void UpdateCpuCoreInfo(Dictionary<int, float> coreTemperatures, Dictionary<int, float> coreLoads)
        {
            if (coreTemperatures.Count == 0) return;

            lock (_sensorLock)
            {
                if (_cpuCores.Length == 0)
                {
                    var indices = coreTemperatures.Keys.OrderBy(k => k).ToList();
                    _cpuCores = indices.Select(i => new CpuCoreInfo { CoreIndex = i }).ToArray();
                }

                foreach (var core in _cpuCores)
                {
                    if (coreTemperatures.TryGetValue(core.CoreIndex, out var temp))
                    {
                        core.RecordTemperature(temp);
                    }

                    if (coreLoads.TryGetValue(core.CoreIndex, out var load))
                    {
                        core.Load = load;
                    }
                }
            }
        }

        private void UpdateGpuSensors(IHardware hardware)
        {
            int gpuLoadPriority = 0;
            int gpuTempPriority = 0;
            float load = 0, temp = 0, memUsed = 0;
            float coreClock = 0, memoryClock = 0, power = 0, hotspotTemp = 0;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        ProcessGpuLoadSensor(sensor, ref load, ref gpuLoadPriority);
                        break;

                    case SensorType.Temperature:
                        ProcessGpuTemperatureSensor(sensor, ref temp, ref gpuTempPriority, ref hotspotTemp);
                        break;

                    case SensorType.SmallData:
                    case SensorType.Data:
                        ProcessGpuMemorySensor(sensor, ref memUsed);
                        break;

                    case SensorType.Clock:
                        ProcessGpuClockSensor(sensor, ref coreClock, ref memoryClock);
                        break;

                    case SensorType.Power:
                        ProcessGpuPowerSensor(sensor, ref power);
                        break;

                    case SensorType.Fan:
                        ProcessGpuFanSensor(sensor);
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

        private void ProcessGpuLoadSensor(ISensor sensor, ref float load, ref int gpuLoadPriority)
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

        private void ProcessGpuTemperatureSensor(ISensor sensor, ref float temp, ref int gpuTempPriority, ref float hotspotTemp)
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

        private void ProcessGpuMemorySensor(ISensor sensor, ref float memUsed)
        {
            if (sensor.SensorType == SensorType.SmallData)
            {
                if (sensor.Name.Contains("Used") ||
                    sensor.Name.Contains("Memory") ||
                    sensor.Name.Contains("Dedicated"))
                {
                    memUsed = sensor.Value.Value / 1024f;
                }
            }
            else if (sensor.SensorType == SensorType.Data)
            {
                if (sensor.Name.Contains("Used") ||
                    sensor.Name.Contains("Memory") ||
                    sensor.Name.Contains("Dedicated"))
                {
                    memUsed = sensor.Value.Value;
                }
            }
        }

        private void ProcessGpuClockSensor(ISensor sensor, ref float coreClock, ref float memoryClock)
        {
            var name = sensor.Name.ToLower();
            if (name.Contains("core") && !name.Contains("memory") && !name.Contains("shader"))
                coreClock = sensor.Value.Value;
            else if (name.Contains("memory") || name.Contains("vram"))
                memoryClock = sensor.Value.Value;
        }

        private void ProcessGpuPowerSensor(ISensor sensor, ref float power)
        {
            var name = sensor.Name.ToLower();
            if (name.Contains("package") || name.Contains("total") || name.Contains("gpu"))
                power = sensor.Value.Value;
        }

        private void ProcessGpuFanSensor(ISensor sensor)
        {
            if (sensor.Name.Contains("GPU") || sensor.Name.Contains("Fan") || _gpuFanSpeed == 0)
            {
                Interlocked.Exchange(ref _gpuFanSpeed, sensor.Value.Value);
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
            // TODO: 主板传感器数据暂未实现
        }

        private void UpdateStorageSensors(IHardware hardware)
        {
            try
            {
                var matchedDisk = FindMatchingDisk(hardware.Name);
                if (matchedDisk == null) return;

                float bestTemp = 0;
                int tempPriority = 0;

                foreach (var sensor in hardware.Sensors)
                {
                    if (!sensor.Value.HasValue) continue;

                    if (sensor.SensorType == SensorType.Temperature)
                    {
                        UpdateStorageTemperature(sensor, ref bestTemp, ref tempPriority);
            }
            else
            {
                UpdateStorageWriteAmplification(sensor, matchedDisk);
                UpdateStorageWearLevel(sensor, matchedDisk);
            }
                }

                if (tempPriority > 0)
                {
                    matchedDisk.Temperature = bestTemp;
                }

                if (string.IsNullOrEmpty(matchedDisk.SmartStatus))
                {
                    matchedDisk.SmartStatus = "OK";
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Storage] 更新存储传感器失败: {ex.Message}");
            }
        }

        private DiskInfo? FindMatchingDisk(string diskName)
        {
            lock (_sensorLock)
            {
                foreach (var disk in _disks)
                {
                    if (diskName.IndexOf(disk.Model, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        disk.Model.IndexOf(diskName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return disk;
                    }
                }

                var modelParts = diskName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (modelParts.Length > 0)
                {
                    foreach (var disk in _disks)
                    {
                        foreach (var part in modelParts)
                        {
                            if (part.Length >= 3 && disk.Model.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                return disk;
                            }
                        }
                    }
                }

                return null;
            }
        }

        private void UpdateStorageTemperature(ISensor sensor, ref float bestTemp, ref int tempPriority)
        {
            var name = sensor.Name.ToLower();
            int priority = 0;

            if (name.Contains("composite") || name.Contains("temperature") || name == "temperature")
                priority = 5;
            else if (name.Contains("drive") || name.Contains("gpu"))
                priority = 4;
            else if (name == "temperature 1" || name.Contains("core"))
                priority = 3;
            else if (name.Contains("temperature 2") || name.Contains("sensor 1"))
                priority = 2;
            else
                priority = 1;

            if (priority > tempPriority)
            {
                bestTemp = sensor.Value.Value;
                tempPriority = priority;
            }
        }

        private void UpdateStorageWriteAmplification(ISensor sensor, DiskInfo matchedDisk)
        {
            switch (sensor.SensorType)
            {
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
                        if (name.Contains("write") && (name.Contains("total") || name.Contains("host")))
                        {
                            matchedDisk.TotalWritesGb = (long)sensor.Value.Value;
                        }
                    }
                    break;
            }
        }

        private void UpdateStorageWearLevel(ISensor sensor, DiskInfo matchedDisk)
        {
            switch (sensor.SensorType)
            {
                case SensorType.Level:
                    {
                        var name = sensor.Name.ToLower();
                        if (name.Contains("remaining") && name.Contains("life"))
                        {
                            matchedDisk.RemainingLife = sensor.Value.Value;
                        }
                        else if (name.Contains("life") && !name.Contains("power"))
                        {
                            matchedDisk.RemainingLife = sensor.Value.Value;
                        }
                    }
                    break;

                case SensorType.TimeSpan:
                    {
                        var name = sensor.Name.ToLower();
                        if (name.Contains("power") && name.Contains("hour"))
                        {
                            matchedDisk.PowerOnHours = (long)sensor.Value.Value;
                        }
                    }
                    break;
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

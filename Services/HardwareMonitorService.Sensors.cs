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
            bool hasLoadValue = false;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        if (sensor.Name == "CPU Total" ||
                            sensor.Name.Contains("Total") ||
                            sensor.Name.Contains("Package"))
                        {
                            Interlocked.Exchange(ref _cpuLoad, sensor.Value.Value);
                            hasLoadValue = true;
                        }
                        break;

                    case SensorType.Temperature:
                        temperatures.Add(sensor.Value.Value);
                        var name = sensor.Name.ToLower();
                        if (name.Contains("package") ||
                            name.Contains("tctl") ||
                            name.Contains("tdie") ||
                            name.Contains("core") ||
                            name.Contains("cpu") ||
                            name.Contains("average"))
                        {
                            Interlocked.Exchange(ref _cpuTemperature, sensor.Value.Value);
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

            if (!hasLoadValue)
            {
                var fallback = GetFirstSensorValue(hardware, SensorType.Load);
                if (fallback > 0) Interlocked.Exchange(ref _cpuLoad, fallback);
            }

            if (temperatures.Count > 0 && Interlocked.CompareExchange(ref _cpuTemperature, 0, 0) == 0)
            {
                Interlocked.Exchange(ref _cpuTemperature, temperatures.Max());
            }

            if (clocks.Count > 0)
            {
                Interlocked.Exchange(ref _cpuFrequency, (float)clocks.Average());
            }
        }

        private void UpdateGpuSensors(IHardware hardware)
        {
            float load = 0, temp = 0, memUsed = 0;
            bool hasLoadValue = false, hasTempValue = false;

            foreach (var sensor in hardware.Sensors)
            {
                if (!sensor.Value.HasValue) continue;

                switch (sensor.SensorType)
                {
                    case SensorType.Load:
                        if (sensor.Name == "GPU Core" ||
                            sensor.Name == "D3D 3D" ||
                            sensor.Name.Contains("Core") ||
                            sensor.Name.Contains("GPU"))
                        {
                            load = sensor.Value.Value;
                            hasLoadValue = true;
                        }
                        break;

                    case SensorType.Temperature:
                        if (sensor.Name == "GPU Core" ||
                            sensor.Name.Contains("Core") ||
                            sensor.Name.Contains("GPU") ||
                            sensor.Name.Contains("Hotspot"))
                        {
                            temp = sensor.Value.Value;
                            hasTempValue = true;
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

                    case SensorType.Fan:
                        if (sensor.Name.Contains("GPU") || sensor.Name.Contains("Fan") || _gpuFanSpeed == 0)
                        {
                            Interlocked.Exchange(ref _gpuFanSpeed, sensor.Value.Value);
                        }
                        break;
                }
            }

            if (!hasLoadValue)
            {
                var fallback = GetFirstSensorValue(hardware, SensorType.Load);
                if (fallback > 0) load = fallback;
            }

            if (!hasTempValue)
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

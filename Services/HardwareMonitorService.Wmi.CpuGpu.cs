using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class HardwareMonitorService
    {
        private void GetCpuNameFromWmi()
        {
            var result = ExecuteWmiQueryRef(
                "SELECT Name, MaxClockSpeed, NumberOfCores, NumberOfLogicalProcessors, L2CacheSize, L3CacheSize, Manufacturer FROM Win32_Processor",
                obj =>
                {
                    var name = obj["Name"]?.ToString()?.Trim();
                    if (string.IsNullOrEmpty(name)) return null;
                    var maxClock = obj["MaxClockSpeed"] != null ? Convert.ToUInt32(obj["MaxClockSpeed"]) : 0;
                    if (maxClock > 0) Interlocked.Exchange(ref _cpuFrequency, maxClock);
                    if (obj["NumberOfCores"] != null) Volatile.Write(ref _cpuCoreCount, Convert.ToInt32(obj["NumberOfCores"]));
                    if (obj["NumberOfLogicalProcessors"] != null) Volatile.Write(ref _cpuThreadCount, Convert.ToInt32(obj["NumberOfLogicalProcessors"]));
                    if (obj["L2CacheSize"] != null) Volatile.Write(ref _cpuL2CacheSize, Convert.ToInt32(obj["L2CacheSize"]));
                    if (obj["L3CacheSize"] != null) Volatile.Write(ref _cpuL3CacheSize, Convert.ToInt32(obj["L3CacheSize"]));
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(manufacturer)) _cpuManufacturer = manufacturer;
                    return name;
                });
            if (result != null) _cpuName = result;
        }

        private void GetCpuDetailsFromWmi()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT SocketDesignation, CurrentVoltage, Stepping, Revision, ProcessorId FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var socket = obj["SocketDesignation"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(socket)) _cpuSocket = socket;

                    try
                    {
                        var voltageObj = obj["CurrentVoltage"];
                        if (voltageObj != null)
                        {
                            var rawVoltage = Convert.ToUInt16(voltageObj);
                            if (rawVoltage > 0)
                            {
                                float v;
                                if ((rawVoltage & 0x80) != 0)
                                    v = (rawVoltage & 0x7F) * 0.1f;
                                else
                                    v = rawVoltage * 0.1f;
                                if (v > 0 && v < 3) Interlocked.Exchange(ref _cpuVoltage, v);
                            }
                        }
                    }
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] CPU电压读取失败: {ex.Message}"); }

                    var stepping = obj["Stepping"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(stepping)) _cpuStepping = stepping;

                    try
                    {
                        var revisionObj = obj["Revision"];
                        if (revisionObj != null)
                        {
                            var revision = Convert.ToUInt16(revisionObj);
                            if (revision > 0) _cpuRevision = revision.ToString();
                        }
                    }
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] CPU Revision读取失败: {ex.Message}"); }

                    break;
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] CPU详细信息获取失败: {ex.Message}");
            }

            if (string.IsNullOrEmpty(_cpuStepping) || string.IsNullOrEmpty(_cpuRevision))
            {
                TryGetCpuSteppingFromRegistry();
            }

            _cpuProcess = DetectCpuProcess(_cpuName);
            TryGetCpuTdp();
        }

        private void TryGetCpuSteppingFromRegistry()
        {
            try
            {
                var identifier = Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0",
                    "Identifier", null)?.ToString();
                if (string.IsNullOrEmpty(identifier)) return;

                if (string.IsNullOrEmpty(_cpuStepping))
                {
                    var match = Regex.Match(identifier, @"Stepping\s+(\d+)", RegexOptions.IgnoreCase);
                    if (match.Success) _cpuStepping = match.Groups[1].Value;
                }

                if (string.IsNullOrEmpty(_cpuRevision))
                {
                    var famMatch = Regex.Match(identifier, @"Family\s+(\d+)\s+Model\s+(\d+)\s+Stepping\s+(\d+)", RegexOptions.IgnoreCase);
                    if (famMatch.Success)
                    {
                        var model = int.Parse(famMatch.Groups[2].Value);
                        var stepping = int.Parse(famMatch.Groups[3].Value);
                        _cpuRevision = ((model << 4) | stepping).ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[Registry] CPU Stepping/Revision获取失败: {ex.Message}");
            }
        }

        private static string DetectCpuProcess(string cpuName)
        {
            if (string.IsNullOrEmpty(cpuName)) return "";

            var name = cpuName.ToLower();

            if (name.Contains("intel"))
            {
                return DetectIntelProcess(cpuName, name);
            }

            if (name.Contains("amd") || name.Contains("ryzen") || name.Contains("epyc") || name.Contains("threadripper"))
            {
                return DetectAmdProcess(cpuName, name);
            }

            return "";
        }

        private static string DetectIntelProcess(string cpuName, string nameLower)
        {
            var match = Regex.Match(cpuName, @"i[3579]-(\d)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int gen))
            {
                return gen switch
                {
                    <= 4 => "22 nm",
                    <= 9 => "14 nm",
                    10 or 11 => "14 nm",
                    12 or 13 => "Intel 7",
                    14 => "Intel 7",
                    _ => ""
                };
            }

            if (nameLower.Contains("core ultra"))
            {
                if (nameLower.Contains("arrow lake")) return "Intel 20A";
                if (nameLower.Contains("lunar lake")) return "Intel 18A";
                return "Intel 4";
            }

            if (nameLower.Contains("xeon") && nameLower.Contains("w-") || nameLower.Contains("xeon") && nameLower.Contains("w_"))
            {
                var xMatch = Regex.Match(cpuName, @"[Ww][-_](\d)");
                if (xMatch.Success && int.TryParse(xMatch.Groups[1].Value, out int xGen))
                {
                    return xGen switch
                    {
                        <= 2 => "14 nm",
                        3 => "Intel 7",
                        _ => ""
                    };
                }
            }

            return "";
        }

        private static string DetectAmdProcess(string cpuName, string nameLower)
        {
            var ryzenMatch = Regex.Match(cpuName, @"(\d{4})");
            if (ryzenMatch.Success && int.TryParse(ryzenMatch.Groups[1].Value, out int modelNum))
            {
                var gen = modelNum / 1000;
                return gen switch
                {
                    1 => "14 nm",
                    2 => "12 nm",
                    3 => "7 nm",
                    4 => "7 nm",
                    5 => "7 nm",
                    6 => "6 nm",
                    7 => "5 nm",
                    8 => "4 nm",
                    9 => "4 nm",
                    _ => ""
                };
            }

            if (nameLower.Contains("epyc"))
            {
                var epycMatch = Regex.Match(cpuName, @"(\d{4})");
                if (epycMatch.Success && int.TryParse(epycMatch.Groups[1].Value, out int epycModel))
                {
                    var series = epycModel / 100;
                    return series switch
                    {
                        7 => "7 nm",
                        9 => "5 nm",
                        _ => ""
                    };
                }
            }

            return "";
        }

        private void TryGetCpuTdp()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI", "SELECT TDP FROM MS_SystemInfo");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var tdp = obj["TDP"];
                    if (tdp != null)
                    {
                        var tdpValue = Convert.ToUInt32(tdp);
                        if (tdpValue > 0)
                        {
                            _cpuTdp = $"{tdpValue} W";
                            return;
                        }
                    }
                    break;
                }
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] TDP WMI查询失败: {ex.Message}"); }

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name, MaxClockSpeed FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var cpuNameStr = obj["Name"]?.ToString()?.Trim() ?? "";
                    var estimated = EstimateTdpFromCpuName(cpuNameStr);
                    if (!string.IsNullOrEmpty(estimated))
                    {
                        _cpuTdp = estimated;
                    }
                    break;
                }
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] TDP估算查询失败: {ex.Message}"); }
        }

        private static string EstimateTdpFromCpuName(string cpuName)
        {
            if (string.IsNullOrEmpty(cpuName)) return "";

            var name = cpuName.ToLower();

            if (name.Contains("intel"))
            {
                if (name.Contains("core ultra 9")) return "125 W";
                if (name.Contains("core ultra 7")) return "65 W";
                if (name.Contains("core ultra 5")) return "65 W";

                if (name.Contains("i9-14")) return "125 W";
                if (name.Contains("i7-14")) return "125 W";
                if (name.Contains("i5-14")) return "65 W";
                if (name.Contains("i3-14")) return "58 W";

                if (name.Contains("i9-13")) return "125 W";
                if (name.Contains("i7-13")) return "125 W";
                if (name.Contains("i5-13")) return "65 W";

                if (name.Contains("i9-12")) return "125 W";
                if (name.Contains("i7-12")) return "65 W";
                if (name.Contains("i5-12")) return "65 W";

                if (name.Contains("i9-11")) return "125 W";
                if (name.Contains("i7-11")) return "65 W";
                if (name.Contains("i5-11")) return "65 W";

                if (name.Contains("i9-10")) return "125 W";
                if (name.Contains("i7-10")) return "65 W";
                if (name.Contains("i5-10")) return "65 W";

                if (name.Contains("i9") || name.Contains("i7")) return "65 W";
                if (name.Contains("i5")) return "65 W";
                if (name.Contains("i3")) return "58 W";

                if (name.Contains("xeon"))
                {
                    if (name.Contains("w-3") || name.Contains("w-2")) return "125 W";
                    return "80 W";
                }
            }

            if (name.Contains("amd"))
            {
                if (name.Contains("ryzen 9 9")) return "120 W";
                if (name.Contains("ryzen 7 9")) return "65 W";
                if (name.Contains("ryzen 5 9")) return "65 W";

                if (name.Contains("ryzen 9 7")) return "120 W";
                if (name.Contains("ryzen 7 7")) return "65 W";
                if (name.Contains("ryzen 5 7")) return "65 W";

                if (name.Contains("ryzen 9 5")) return "105 W";
                if (name.Contains("ryzen 7 5")) return "65 W";
                if (name.Contains("ryzen 5 5")) return "65 W";

                if (name.Contains("ryzen 9")) return "105 W";
                if (name.Contains("ryzen 7")) return "65 W";
                if (name.Contains("ryzen 5")) return "65 W";
                if (name.Contains("ryzen 3")) return "65 W";

                if (name.Contains("threadripper")) return "180 W";
                if (name.Contains("epyc")) return "155 W";
            }

            return "";
        }

        private void GetGpuNameFromWmi()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM, DriverVersion, DriverDate, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
                var gpuList = new List<GpuInfo>();
                var index = 0;

                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString()?.Trim();
                    var ram = obj["AdapterRAM"] != null ? Convert.ToInt64(obj["AdapterRAM"]) : 0;

                    if (!string.IsNullOrEmpty(name) && !name.Contains("Microsoft Basic Display"))
                    {
                        var gpu = BuildGpuInfoFromObject(obj, name, ram, ref index);
                        gpuList.Add(gpu);
                        LogDebug($"[WMI] GPU{index}: {name}, 显存: {ram / 1024f / 1024f / 1024f:F1} GB, 独立显卡: {gpu.IsDiscrete}");
                    }
                }

                SetDefaultGpu(gpuList);
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] GPU 获取失败: {ex.Message}");
            }
        }

        private GpuInfo BuildGpuInfoFromObject(ManagementObject obj, string name, long ram, ref int index)
        {
            var isDiscrete = IsDiscreteGpu(name, ram);
            var driver = obj["DriverVersion"]?.ToString()?.Trim() ?? "";
            var driverVersion = "";
            if (!string.IsNullOrEmpty(driver))
            {
                var driverParts = driver.Split('.');
                driverVersion = driverParts.Length >= 4
                    ? string.Join(".", driverParts[^4..])
                    : driver;
            }

            var driverDate = "";
            try
            {
                var dateObj = obj["DriverDate"];
                if (dateObj != null)
                {
                    var dt = ManagementDateTimeConverter.ToDateTime(dateObj.ToString()!);
                    driverDate = dt.ToString("yyyy-MM-dd");
                }
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] GPU驱动日期读取失败: {ex.Message}"); }

            var currentResolution = "";
            try
            {
                var hRes = obj["CurrentHorizontalResolution"];
                var vRes = obj["CurrentVerticalResolution"];
                if (hRes != null && vRes != null)
                {
                    currentResolution = $"{hRes}×{vRes}";
                }
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] GPU分辨率读取失败: {ex.Message}"); }

            var refreshRate = 0;
            try
            {
                var rr = obj["CurrentRefreshRate"];
                if (rr != null) refreshRate = Convert.ToInt32(rr);
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] GPU刷新率读取失败: {ex.Message}"); }

            return new GpuInfo
            {
                Name = name,
                MemoryTotal = ram / 1024f / 1024f / 1024f,
                DriverVersion = driverVersion,
                IsDiscrete = isDiscrete,
                Index = index++,
                DriverDate = driverDate,
                CurrentResolution = currentResolution,
                CurrentRefreshRate = refreshRate
            };
        }

        private void SetDefaultGpu(List<GpuInfo> gpuList)
        {
            if (gpuList.Count > 0)
            {
                lock (_sensorLock)
                {
                    _gpus = gpuList.ToArray();
                    var discreteGpu = gpuList.FirstOrDefault(g => g.IsDiscrete);
                    Volatile.Write(ref _currentGpuIndex, discreteGpu != null ? discreteGpu.Index : 0);
                    LogDebug($"[WMI] 共 {gpuList.Count} 个GPU, 默认显示: GPU{Volatile.Read(ref _currentGpuIndex)} ({_gpus[Volatile.Read(ref _currentGpuIndex)].Name})");
                }
            }
        }

        private static bool IsDiscreteGpu(string name, long ram)
        {
            var nameLower = name.ToLower();
            if (nameLower.Contains("nvidia") || nameLower.Contains("geforce") || nameLower.Contains("rtx") || nameLower.Contains("gtx"))
                return true;
            if (nameLower.Contains("amd radeon") && !nameLower.Contains("integrated"))
                return true;
            if (nameLower.Contains("radeon rx") || nameLower.Contains("radeon pro"))
                return true;
            if (ram > 2L * 1024 * 1024 * 1024)
                return true;
            return false;
        }

        private void GetMemoryInfo()
        {
            try
            {
                long totalCapacity = 0;
                var memoryTypes = new HashSet<string>();
                var speeds = new List<uint>();

                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var capacity = obj["Capacity"] != null ? Convert.ToInt64(obj["Capacity"]) : 0;
                    totalCapacity += capacity;

                    var memType = 0;
                    try { memType = obj["SMBIOSMemoryType"] != null ? Convert.ToUInt16(obj["SMBIOSMemoryType"]) : 0; } catch (Exception ex) { _logService.LogDiagnostic($"[WMI] SMBIOSMemoryType读取失败: {ex.Message}"); }
                    if (memType == 0)
                        memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : 0;
                    var speed = obj["Speed"] != null ? Convert.ToUInt32(obj["Speed"]) : 0;
                    if (speed > 0) speeds.Add(speed);

                    string typeStr = FormatHelper.GetMemoryTypeName(memType);
                    if (!string.IsNullOrEmpty(typeStr)) memoryTypes.Add(typeStr);
                }

                var totalGB = totalCapacity / 1024.0 / 1024.0 / 1024.0;
                Interlocked.Exchange(ref _memoryTotal, (float)totalGB);

                var typeInfo = memoryTypes.Count > 0 ? string.Join("/", memoryTypes) : "";
                var speedInfo = speeds.Count > 0 ? $" @{speeds.Max()}MHz" : "";

                if (totalGB >= 1024)
                {
                    _memoryInfo = $"{totalGB / 1024:F1}TB {typeInfo}{speedInfo}".Trim();
                }
                else
                {
                    _memoryInfo = $"{totalGB:F0}GB {typeInfo}{speedInfo}".Trim();
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 内存信息获取失败: {ex.Message}");
                _memoryInfo = "内存";
            }
        }
    }
}

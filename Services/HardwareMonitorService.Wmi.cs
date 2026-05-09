using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    internal static class NativeMethods
    {
        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetFirmwareType(ref uint firmwareType);
    }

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
                    if (string.IsNullOrEmpty(name)) return null!;
                    var maxClock = obj["MaxClockSpeed"] != null ? Convert.ToUInt32(obj["MaxClockSpeed"]) : 0;
                    if (maxClock > 0) Interlocked.Exchange(ref _cpuFrequency, maxClock);
                    if (obj["NumberOfCores"] != null) Volatile.Write(ref _cpuCoreCount, Convert.ToInt32(obj["NumberOfCores"]));
                    if (obj["NumberOfLogicalProcessors"] != null) Volatile.Write(ref _cpuThreadCount, Convert.ToInt32(obj["NumberOfLogicalProcessors"]));
                    if (obj["L2CacheSize"] != null) Volatile.Write(ref _cpuL2CacheSize, Convert.ToInt32(obj["L2CacheSize"]));
                    if (obj["L3CacheSize"] != null) Volatile.Write(ref _cpuL3CacheSize, Convert.ToInt32(obj["L3CacheSize"]));
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(manufacturer)) _cpuManufacturer = manufacturer;
                    return name!;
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
                    catch { }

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
                    catch { }

                    break;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] CPU详细信息获取失败: {ex.Message}");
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
                    var match = System.Text.RegularExpressions.Regex.Match(identifier, @"Stepping\s+(\d+)", RegexOptions.IgnoreCase);
                    if (match.Success) _cpuStepping = match.Groups[1].Value;
                }

                if (string.IsNullOrEmpty(_cpuRevision))
                {
                    var famMatch = System.Text.RegularExpressions.Regex.Match(identifier, @"Family\s+(\d+)\s+Model\s+(\d+)\s+Stepping\s+(\d+)", RegexOptions.IgnoreCase);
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
                LogDebug($"[Registry] CPU Stepping/Revision获取失败: {ex.Message}");
            }
        }

        private static string DetectCpuProcess(string cpuName)
        {
            if (string.IsNullOrEmpty(cpuName)) return "";

            var name = cpuName.ToLower();

            if (name.Contains("intel"))
            {
                var match = System.Text.RegularExpressions.Regex.Match(cpuName, @"i[3579]-(\d)");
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

                if (name.Contains("core ultra"))
                {
                    if (name.Contains("arrow lake")) return "Intel 20A";
                    if (name.Contains("lunar lake")) return "Intel 18A";
                    return "Intel 4";
                }

                if (name.Contains("xeon") && name.Contains("w-") || name.Contains("xeon") && name.Contains("w_"))
                {
                    var xMatch = System.Text.RegularExpressions.Regex.Match(cpuName, @"[Ww][-_](\d)");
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
            }

            if (name.Contains("amd") || name.Contains("ryzen") || name.Contains("epyc") || name.Contains("threadripper"))
            {
                var ryzenMatch = System.Text.RegularExpressions.Regex.Match(cpuName, @"(\d{4})");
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

                if (name.Contains("epyc"))
                {
                    var epycMatch = System.Text.RegularExpressions.Regex.Match(cpuName, @"(\d{4})");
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
            catch { }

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
            catch { }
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
                    var driver = obj["DriverVersion"]?.ToString()?.Trim() ?? "";

                    if (!string.IsNullOrEmpty(name) && !name.Contains("Microsoft Basic Display"))
                    {
                        var isDiscrete = IsDiscreteGpu(name, ram);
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
                        catch { }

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
                        catch { }

                        var refreshRate = 0;
                        try
                        {
                            var rr = obj["CurrentRefreshRate"];
                            if (rr != null) refreshRate = Convert.ToInt32(rr);
                        }
                        catch { }

                        gpuList.Add(new GpuInfo
                        {
                            Name = name,
                            MemoryTotal = ram / 1024f / 1024f / 1024f,
                            DriverVersion = driverVersion,
                            IsDiscrete = isDiscrete,
                            Index = index++,
                            DriverDate = driverDate,
                            CurrentResolution = currentResolution,
                            CurrentRefreshRate = refreshRate
                        });

                        LogDebug($"[WMI] GPU{index}: {name}, 显存: {ram / 1024f / 1024f / 1024f:F1} GB, 独立显卡: {isDiscrete}");
                    }
                }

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
            catch (Exception ex)
            {
                LogDebug($"[WMI] GPU 获取失败: {ex.Message}");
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

                using var searcher = new ManagementObjectSearcher("SELECT Capacity, MemoryType, Speed FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var capacity = obj["Capacity"] != null ? Convert.ToInt64(obj["Capacity"]) : 0;
                    totalCapacity += capacity;

                    var memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : 0;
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
                LogDebug($"[WMI] 内存信息获取失败: {ex.Message}");
                _memoryInfo = "内存";
            }
        }

        private void GetOsInfo()
        {
            GetOsCaptionFromWmi();
            GetOsVersionFromRegistry();

            if (string.IsNullOrEmpty(_osName) || _osName == "Unknown OS")
            {
                _osName = $"Windows {Environment.OSVersion.Version.Major}.{Environment.OSVersion.Version.Minor}";
            }
        }

        private void GetOsCaptionFromWmi()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Caption, Version, InstallDate, OSArchitecture, TotalVirtualMemorySize FROM Win32_OperatingSystem");
                foreach (ManagementObject os in searcher.Get())
                {
                    var caption = os["Caption"]?.ToString() ?? "";
                    var version = os["Version"]?.ToString() ?? "";
                    var arch = os["OSArchitecture"]?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(arch)) _osArchitecture = arch;
                    if (!string.IsNullOrEmpty(caption))
                    {
                        caption = AdjustCaptionForWindows11(caption);
                        var displayVersion = Registry.GetValue(
                            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                            "DisplayVersion", null)?.ToString();
                        var versionInfo = !string.IsNullOrEmpty(displayVersion) ? displayVersion : version;
                        _osName = $"{caption} ({versionInfo})";
                    }

                    try
                    {
                        var totalVirtual = os["TotalVirtualMemorySize"];
                        if (totalVirtual != null)
                        {
                            var kb = Convert.ToUInt64(totalVirtual);
                            var gb = kb / 1024.0 / 1024.0;
                            _virtualMemoryTotal = gb >= 1024 ? $"{gb / 1024:F1} TB" : $"{gb:F0} GB";
                        }
                    }
                    catch { }

                    ParseInstallDate(os["InstallDate"]);
                    break;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 获取OS信息失败: {ex.Message}");
            }
        }

        private static string AdjustCaptionForWindows11(string caption)
        {
            var build = Registry.GetValue(
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                "CurrentBuild", null)?.ToString();
            if (!string.IsNullOrEmpty(build) && int.TryParse(build, out var buildNumber) && buildNumber >= 22000)
            {
                caption = caption.Replace("Windows 10", "Windows 11");
            }
            return caption;
        }

        private void ParseInstallDate(object? installDateObj)
        {
            if (installDateObj == null) return;
            try
            {
                var installDateStr = installDateObj.ToString();
                if (!string.IsNullOrEmpty(installDateStr))
                {
                    var dt = ManagementDateTimeConverter.ToDateTime(installDateStr);
                    _osInstallDate = dt.ToString("yyyy-MM-dd");
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 解析安装日期失败: {ex.Message}");
            }
        }

        private void GetOsVersionFromRegistry()
        {
            try
            {
                var build = Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                    "CurrentBuild", null)?.ToString();
                var ubr = Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                    "UBR", null);

                if (!string.IsNullOrEmpty(build))
                {
                    var ubrStr = ubr != null ? $".{ubr}" : "";
                    _osVersion = $"Build {build}{ubrStr}";
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Registry] 获取OS版本号失败: {ex.Message}");
            }
        }

        private void GetActivationStatus()
        {
            _windowsActivated = CheckWindowsActivation();
            CheckOfficeStatus();
        }

        private bool CheckWindowsActivation()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT LicenseStatus FROM SoftwareLicensingProduct " +
                    "WHERE ApplicationID = '55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL");

                foreach (ManagementObject product in searcher.Get())
                {
                    var licenseStatus = product["LicenseStatus"] != null ? Convert.ToUInt32(product["LicenseStatus"]) : 0;
                    if (licenseStatus == 1)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 检查Windows激活状态失败: {ex.Message}");
            }

            return false;
        }

        private void CheckOfficeStatus()
        {
            _officeInstalled = false;
            _officeActivated = false;

            try
            {
                var officeKeys = new[]
                {
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Office\ClickToRun\Configuration",
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Office\ClickToRun\Configuration"
                };

                foreach (var keyPath in officeKeys)
                {
                    var version = Registry.GetValue(keyPath, "VersionToReport", null);
                    if (version != null)
                    {
                        _officeInstalled = true;
                        break;
                    }
                }

                if (!_officeInstalled)
                {
                    var uninstallPaths = new[]
                    {
                        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                    };

                    foreach (var uninstallPath in uninstallPaths)
                    {
                        using var uninstallKey = Registry.LocalMachine.OpenSubKey(uninstallPath);
                        if (uninstallKey == null) continue;

                        foreach (var subKeyName in uninstallKey.GetSubKeyNames())
                        {
                            using var subKey = uninstallKey.OpenSubKey(subKeyName);
                            var displayName = subKey?.GetValue("DisplayName")?.ToString() ?? "";
                            if (displayName.Contains("Microsoft Office", StringComparison.OrdinalIgnoreCase) ||
                                displayName.Contains("Microsoft 365", StringComparison.OrdinalIgnoreCase))
                            {
                                _officeInstalled = true;
                                break;
                            }
                        }
                        if (_officeInstalled) break;
                    }
                }

                if (_officeInstalled)
                {
                    _officeActivated = CheckOfficeActivation();
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Registry] 检查Office安装状态失败: {ex.Message}");
            }
        }

        private bool CheckOfficeActivation()
        {
            if (CheckOfficeLicenseViaWmi()) return true;
            if (CheckOfficeSubscriptionViaRegistry()) return true;
            return false;
        }

        private bool CheckOfficeLicenseViaWmi()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT LicenseStatus FROM SoftwareLicensingProduct " +
                    "WHERE ApplicationID = '0ff1ce15-a989-479d-af46-f275c6370663' AND PartialProductKey IS NOT NULL");

                foreach (ManagementObject product in searcher.Get())
                {
                    var licenseStatus = product["LicenseStatus"] != null ? Convert.ToUInt32(product["LicenseStatus"]) : 0;
                    if (licenseStatus == 1) return true;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 检查Office激活状态失败: {ex.Message}");
            }
            return false;
        }

        private bool CheckOfficeSubscriptionViaRegistry()
        {
            try
            {
                var subscriptionPaths = new[]
                {
                    @"SOFTWARE\Microsoft\Office\16.0\Common\Licensing\LicensingNext",
                    @"SOFTWARE\Microsoft\Office\16.0\Common\Licensing\SvcApi",
                    @"SOFTWARE\Microsoft\Office\16.0\Registration"
                };

                foreach (var path in subscriptionPaths)
                {
                    using var key = Registry.LocalMachine.OpenSubKey(path);
                    if (key == null) continue;

                    foreach (var valueName in key.GetValueNames())
                    {
                        var value = key.GetValue(valueName)?.ToString() ?? "";
                        if (value.Contains("O365", StringComparison.OrdinalIgnoreCase) ||
                            value.Contains("2021", StringComparison.OrdinalIgnoreCase) ||
                            value.Contains("2019", StringComparison.OrdinalIgnoreCase) ||
                            value.Contains("Subscription", StringComparison.OrdinalIgnoreCase) ||
                            valueName.Contains("O365", StringComparison.OrdinalIgnoreCase) ||
                            valueName.Contains("Subscription", StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }

                var userSubscriptionPaths = new[]
                {
                    @"SOFTWARE\Microsoft\Office\16.0\Common\Identity\Identities",
                    @"SOFTWARE\Microsoft\Office\16.0\Common\Licensing\SvcApi"
                };

                foreach (var path in userSubscriptionPaths)
                {
                    using var key = Registry.CurrentUser.OpenSubKey(path);
                    if (key != null && key.SubKeyCount > 0) return true;
                }

                using var identityKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Office\16.0\Common\Identity");
                if (identityKey != null)
                {
                    var connected = identityKey.GetValue("ConnectedToInternet");
                    var userEmail = identityKey.GetValue("DefaultSignInEmailAddress");
                    if (connected != null || userEmail != null) return true;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[Registry] 检查Office订阅状态失败: {ex.Message}");
            }
            return false;
        }

        private static string DetermineRealInterfaceType(string wmiInterfaceType, string pnpDeviceId)
        {
            if (string.IsNullOrEmpty(pnpDeviceId)) return wmiInterfaceType;

            var pnpUpper = pnpDeviceId.ToUpperInvariant();

            if (pnpUpper.Contains("NVME")) return "NVMe";
            if (pnpUpper.StartsWith("USBSTOR")) return "USB";

            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + pnpDeviceId);
                if (key != null)
                {
                    var service = key.GetValue("Service")?.ToString()?.ToUpperInvariant() ?? "";
                    if (service.Contains("NVME") || service.Contains("STORNVME")) return "NVMe";
                    if (service.Contains("AHCI") || service.Contains("STORAHCI") || service.Contains("MSAHCI")) return "SATA";
                    if (service.Contains("USB") || service.Contains("USBSTOR")) return "USB";
                    if (service.Contains("SAS")) return "SAS";
                    if (service.Contains("RAID")) return "RAID";
                }

                var parts = pnpDeviceId.Split('\\');
                if (parts.Length >= 2)
                {
                    var parentDeviceId = string.Join("\\", parts[..^1]);
                    using var parentKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + parentDeviceId);
                    if (parentKey != null)
                    {
                        var parentService = parentKey.GetValue("Service")?.ToString()?.ToUpperInvariant() ?? "";
                        if (parentService.Contains("NVME") || parentService.Contains("STORNVME")) return "NVMe";
                        if (parentService.Contains("AHCI") || parentService.Contains("STORAHCI") || parentService.Contains("MSAHCI")) return "SATA";
                        if (parentService.Contains("USB") || parentService.Contains("USBSTOR")) return "USB";
                        if (parentService.Contains("SAS")) return "SAS";
                        if (parentService.Contains("RAID")) return "RAID";

                        var classGuid = parentKey.GetValue("ClassGUID")?.ToString() ?? "";
                        var compatibleIds = parentKey.GetValue("CompatibleIDs") as string[];
                        if (compatibleIds != null)
                        {
                            foreach (var cid in compatibleIds)
                            {
                                if (cid.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) return "NVMe";
                            }
                        }
                    }
                }
            }
            catch { }

            if (wmiInterfaceType.Equals("IDE", StringComparison.OrdinalIgnoreCase)) return "SATA";
            if (wmiInterfaceType.Equals("SCSI", StringComparison.OrdinalIgnoreCase))
            {
                if (!pnpUpper.Contains("SAS") && !pnpUpper.Contains("RAID"))
                    return "SATA";
            }

            return wmiInterfaceType;
        }

        private void GetDiskInfo()
        {
            try
            {
                var diskDict = new Dictionary<string, DiskInfo>();
                var diskIndexMap = new Dictionary<int, DiskInfo>();

                using (var diskSearcher = new ManagementObjectSearcher(
                    "SELECT Model, SerialNumber, InterfaceType, MediaType, FirmwareRevision, Size, Partitions, DeviceID, Index, PNPDeviceID FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject obj in diskSearcher.Get())
                    {
                        var model = obj["Model"]?.ToString()?.Trim() ?? "未知磁盘";
                        var serialNumber = obj["SerialNumber"]?.ToString()?.Trim() ?? "";
                        var interfaceType = obj["InterfaceType"]?.ToString()?.Trim() ?? "";
                        var mediaType = obj["MediaType"]?.ToString()?.Trim() ?? "";
                        var firmwareRevision = obj["FirmwareRevision"]?.ToString()?.Trim() ?? "";
                        var size = obj["Size"] != null ? Convert.ToInt64(obj["Size"]) : 0L;
                        var partitions = obj["Partitions"] != null ? Convert.ToInt32(obj["Partitions"]) : 0;
                        var deviceId = obj["DeviceID"]?.ToString()?.Trim() ?? "";
                        var index = obj["Index"] != null ? Convert.ToInt32(obj["Index"]) : -1;
                        var pnpDeviceId = obj["PNPDeviceID"]?.ToString()?.Trim() ?? "";

                        var disk = new DiskInfo
                        {
                            Name = model,
                            Model = model,
                            SerialNumber = serialNumber,
                            InterfaceType = DetermineRealInterfaceType(interfaceType, pnpDeviceId),
                            MediaType = mediaType,
                            FirmwareRevision = firmwareRevision,
                            TotalSize = size,
                            UsedSize = 0,
                            PartitionCount = partitions,
                            DeviceId = deviceId,
                            PnpDeviceId = pnpDeviceId,
                            SmartStatus = ""
                        };

                        diskDict[deviceId] = disk;
                        if (index >= 0) diskIndexMap[index] = disk;
                    }
                }

                GetSmartStatus(diskDict);

                var partitionList = new List<(int DiskIndex, PartitionInfo Partition)>();

                using (var partSearcher = new ManagementObjectSearcher(
                    "SELECT DiskIndex, DeviceID FROM Win32_DiskPartition"))
                {
                    foreach (ManagementObject obj in partSearcher.Get())
                    {
                        var diskIndex = obj["DiskIndex"] != null ? Convert.ToInt32(obj["DiskIndex"]) : -1;
                        var partDeviceId = obj["DeviceID"]?.ToString()?.Trim() ?? "";

                        if (diskIndex >= 0 && !string.IsNullOrEmpty(partDeviceId))
                        {
                            try
                            {
                                using var ldSearcher = new ManagementObjectSearcher(
                                    $"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID=\"{partDeviceId}\"}} WHERE ResultClass=Win32_LogicalDisk");
                                foreach (ManagementObject ld in ldSearcher.Get())
                                {
                                    var driveLetter = ld["DeviceID"]?.ToString()?.Trim() ?? "";
                                    if (string.IsNullOrEmpty(driveLetter)) continue;

                                    var volumeLabel = ld["VolumeName"]?.ToString()?.Trim() ?? "";
                                    var ldSize = ld["Size"] != null ? Convert.ToInt64(ld["Size"]) : 0L;
                                    var freeSpace = ld["FreeSpace"] != null ? Convert.ToInt64(ld["FreeSpace"]) : 0L;
                                    var usedSize = ldSize - freeSpace;
                                    var usedPercent = ldSize > 0 ? (float)((double)usedSize / ldSize * 100) : 0;

                                    partitionList.Add((diskIndex, new PartitionInfo
                                    {
                                        DriveLetter = driveLetter + "\\",
                                        Label = string.IsNullOrEmpty(volumeLabel) ? "本地磁盘" : volumeLabel,
                                        TotalSize = ldSize,
                                        UsedSize = usedSize,
                                        FreeSize = freeSpace,
                                        UsedPercent = usedPercent
                                    }));
                                }
                            }
                            catch { }
                        }
                    }
                }

                foreach (var (diskIndex, partition) in partitionList)
                {
                    if (diskIndexMap.TryGetValue(diskIndex, out var disk))
                    {
                        var parts = disk.Partitions.ToList();
                        parts.Add(partition);
                        disk.Partitions = parts.ToArray();
                        disk.UsedSize += partition.UsedSize;
                    }
                }

                foreach (var disk in diskDict.Values)
                {
                    if (disk.Partitions.Length == 0 && disk.TotalSize > 0)
                    {
                        var drives = DriveInfo.GetDrives()
                            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                            .ToList();

                        var unassigned = new List<PartitionInfo>();
                        foreach (var drive in drives)
                        {
                            var alreadyAssigned = diskDict.Values
                                .Any(d => d.Partitions.Any(p => p.DriveLetter == drive.Name));
                            if (!alreadyAssigned)
                            {
                                var usedPercent = (double)(drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize * 100;
                                unassigned.Add(new PartitionInfo
                                {
                                    DriveLetter = drive.Name,
                                    Label = string.IsNullOrEmpty(drive.VolumeLabel) ? "本地磁盘" : drive.VolumeLabel,
                                    TotalSize = drive.TotalSize,
                                    UsedSize = drive.TotalSize - drive.AvailableFreeSpace,
                                    FreeSize = drive.AvailableFreeSpace,
                                    UsedPercent = (float)usedPercent
                                });
                                disk.UsedSize += drive.TotalSize - drive.AvailableFreeSpace;
                            }
                        }
                        if (unassigned.Count > 0)
                        {
                            disk.Partitions = unassigned.ToArray();
                        }
                    }
                }

                var result = diskDict.Values.Where(d => d.TotalSize > 0).OrderBy(d => d.DeviceId).ToArray();

                if (result.Length == 0)
                {
                    result = BuildFallbackDiskInfo();
                }

                lock (_sensorLock) { _disks = result; }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 磁盘信息获取失败: {ex.Message}");
                lock (_sensorLock) { _disks = BuildFallbackDiskInfo(); }
            }
        }

        private DiskInfo[] BuildFallbackDiskInfo()
        {
            try
            {
                var partitions = new List<PartitionInfo>();
                var drives = DriveInfo.GetDrives()
                    .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                    .ToList();

                foreach (var drive in drives)
                {
                    var usedPercent = (double)(drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize * 100;
                    partitions.Add(new PartitionInfo
                    {
                        DriveLetter = drive.Name,
                        Label = string.IsNullOrEmpty(drive.VolumeLabel) ? "本地磁盘" : drive.VolumeLabel,
                        TotalSize = drive.TotalSize,
                        UsedSize = drive.TotalSize - drive.AvailableFreeSpace,
                        FreeSize = drive.AvailableFreeSpace,
                        UsedPercent = (float)usedPercent
                    });
                }

                return new[]
                {
                    new DiskInfo
                    {
                        Name = "本地存储",
                        Model = "本地存储",
                        TotalSize = partitions.Sum(p => p.TotalSize),
                        UsedSize = partitions.Sum(p => p.UsedSize),
                        Partitions = partitions.ToArray()
                    }
                };
            }
            catch
            {
                return Array.Empty<DiskInfo>();
            }
        }

        private void GetSmartStatus(Dictionary<string, DiskInfo> diskDict)
        {
            try
            {
                using var diskSearcher = new ManagementObjectSearcher("SELECT DeviceID, PNPDeviceID, Status FROM Win32_DiskDrive");
                var diskList = diskSearcher.Get().Cast<ManagementObject>().ToList();

                foreach (var diskObj in diskList)
                {
                    var deviceId = diskObj["DeviceID"]?.ToString()?.Trim() ?? "";
                    var status = diskObj["Status"]?.ToString()?.Trim() ?? "";

                    if (!string.IsNullOrEmpty(status) && diskDict.TryGetValue(deviceId, out var disk))
                    {
                        if (status.Equals("OK", StringComparison.OrdinalIgnoreCase))
                        {
                            if (string.IsNullOrEmpty(disk.SmartStatus)) disk.SmartStatus = "OK";
                        }
                        else if (status.Equals("Degraded", StringComparison.OrdinalIgnoreCase) ||
                                 status.Equals("Error", StringComparison.OrdinalIgnoreCase))
                        {
                            disk.SmartStatus = "Bad";
                        }
                    }
                }

                using var smartSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT InstanceName, PredictFailure FROM MSStorageDriver_FailurePredictStatus");
                foreach (ManagementObject smartObj in smartSearcher.Get())
                {
                    var instanceName = smartObj["InstanceName"]?.ToString()?.Trim() ?? "";
                    var predictFailure = smartObj["PredictFailure"] != null && Convert.ToBoolean(smartObj["PredictFailure"]);

                    if (string.IsNullOrEmpty(instanceName)) continue;

                    foreach (var diskObj in diskList)
                    {
                        var pnpDeviceId = diskObj["PNPDeviceID"]?.ToString()?.Trim() ?? "";
                        var deviceId = diskObj["DeviceID"]?.ToString()?.Trim() ?? "";

                        if (string.IsNullOrEmpty(pnpDeviceId) || !instanceName.StartsWith(pnpDeviceId, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (diskDict.TryGetValue(deviceId, out var disk))
                        {
                            disk.SmartStatus = predictFailure ? "Bad" : "OK";
                        }
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] SMART状态获取失败: {ex.Message}");
            }
        }

        private void GetNetworkInfo()
        {
            try
            {
                var networks = new List<NetworkInfo>();
                var allInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                                 ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                 ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .ToList();

                var wmiNetDict = new Dictionary<string, (string DriverVersion, long Speed, bool DhcpEnabled, string DnsServers)>();
                try
                {
                    using var netSearcher = new ManagementObjectSearcher(
                        "SELECT Name, DriverVersion, Speed, NetConnectionID FROM Win32_NetworkAdapter WHERE NetConnectionStatus = 2");
                    foreach (ManagementObject obj in netSearcher.Get())
                    {
                        var name = obj["Name"]?.ToString()?.Trim() ?? "";
                        var driverVer = obj["DriverVersion"]?.ToString()?.Trim() ?? "";
                        var speed = obj["Speed"] != null ? Convert.ToInt64(obj["Speed"]) : 0L;
                        wmiNetDict[name] = (driverVer, speed, false, "");
                    }
                }
                catch { }

                var wmiIpDict = new Dictionary<string, (bool DhcpEnabled, string DnsServers)>();
                try
                {
                    using var ipSearcher = new ManagementObjectSearcher(
                        "SELECT SettingID, DHCPEnabled, DNSServerSearchOrder FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = True");
                    foreach (ManagementObject obj in ipSearcher.Get())
                    {
                        var settingId = obj["SettingID"]?.ToString()?.Trim() ?? "";
                        var dhcp = obj["DHCPEnabled"] != null && Convert.ToBoolean(obj["DHCPEnabled"]);
                        var dns = "";
                        try
                        {
                            var dnsArr = obj["DNSServerSearchOrder"] as string[];
                            if (dnsArr != null && dnsArr.Length > 0)
                                dns = string.Join(", ", dnsArr);
                        }
                        catch { }
                        if (!string.IsNullOrEmpty(settingId))
                            wmiIpDict[settingId] = (dhcp, dns);
                    }
                }
                catch { }

                foreach (var ni in allInterfaces)
                {
                    var ipProps = ni.GetIPProperties();
                    var ipv4Address = ipProps.UnicastAddresses
                        .FirstOrDefault(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                        .Address.ToString();

                    if (!string.IsNullOrEmpty(ipv4Address))
                    {
                        var macBytes = ni.GetPhysicalAddress().GetAddressBytes();
                        var macAddress = macBytes.Length > 0
                            ? string.Join(":", macBytes.Select(b => b.ToString("X2")))
                            : "";

                        var subnetMask = ipProps.UnicastAddresses
                            .FirstOrDefault(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                            .IPv4Mask?.ToString() ?? "";

                        var gateway = ipProps.GatewayAddresses
                            .FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                            .Address.ToString() ?? "";

                        var driverVersion = "";
                        var linkSpeed = 0L;
                        var dhcpEnabled = false;
                        var dnsServers = "";

                        if (wmiNetDict.TryGetValue(ni.Description ?? "", out var wmiNet))
                        {
                            driverVersion = wmiNet.DriverVersion;
                            linkSpeed = wmiNet.Speed;
                        }

                        if (wmiIpDict.TryGetValue(ni.Id ?? "", out var wmiIp))
                        {
                            dhcpEnabled = wmiIp.DhcpEnabled;
                            dnsServers = wmiIp.DnsServers;
                        }

                        networks.Add(new NetworkInfo
                        {
                            Name = ni.Name,
                            AdapterName = ni.Description ?? ni.Name,
                            IpAddress = ipv4Address,
                            MacAddress = macAddress,
                            SubnetMask = subnetMask,
                            Gateway = gateway,
                            DownloadSpeed = 0,
                            UploadSpeed = 0,
                            DriverVersion = FormatDriverVersion(driverVersion),
                            LinkSpeed = linkSpeed,
                            DhcpEnabled = dhcpEnabled,
                            DnsServers = dnsServers
                        });

                        var stats = ni.GetIPv4Statistics();
                        _networkStats[ni.Id ?? ""] = new NetworkStats
                        {
                            LastBytesReceived = stats.BytesReceived,
                            LastBytesSent = stats.BytesSent,
                            LastUpdate = DateTime.Now
                        };
                    }
                }

                lock (_networkLock) { _networks = networks.ToArray(); }
                _lastNetworkUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 网络信息获取失败: {ex.Message}");
                lock (_networkLock) { _networks = Array.Empty<NetworkInfo>(); }
            }
        }

        private static string FormatDriverVersion(string version)
        {
            if (string.IsNullOrEmpty(version)) return "";
            var parts = version.Split('.');
            if (parts.Length >= 4)
                return string.Join(".", parts[^4..]);
            return version;
        }

        private void UpdateNetworkSpeed()
        {
            if (_networks.Length == 0)
            {
                GetNetworkInfo();
                return;
            }

            var now = DateTime.Now;
            var elapsed = (now - _lastNetworkUpdate).TotalSeconds;

            if (elapsed < 0.5) return;

            try
            {
                var currentInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                                 ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                 ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .ToList();

                lock (_networkLock)
                {
                    foreach (var ni in currentInterfaces)
                    {
                        var network = _networks.FirstOrDefault(n => n.Name == ni.Name);
                        if (network == null) continue;

                        var stats = ni.GetIPv4Statistics();

                        if (_networkStats.TryGetValue(ni.Id, out var networkStat))
                        {
                            var timeDiff = (now - networkStat.LastUpdate).TotalSeconds;
                            if (timeDiff > 0)
                            {
                                var receivedDiff = stats.BytesReceived - networkStat.LastBytesReceived;
                                var sentDiff = stats.BytesSent - networkStat.LastBytesSent;

                                network.UpdateSpeed(
                                    receivedDiff >= 0 ? (float)(receivedDiff / timeDiff) : network.DownloadSpeed,
                                    sentDiff >= 0 ? (float)(sentDiff / timeDiff) : network.UploadSpeed
                                );
                            }

                            networkStat.LastBytesReceived = stats.BytesReceived;
                            networkStat.LastBytesSent = stats.BytesSent;
                            networkStat.LastUpdate = now;
                        }
                    }
                }

                _lastNetworkUpdate = now;
            }
            catch (Exception ex)
            {
                LogDebug($"[Network] 更新网络速度失败: {ex.Message}");
            }
        }

        private void GetMotherboardInfo()
        {
            try
            {
                using var csSearcher = new ManagementObjectSearcher("SELECT Model, Manufacturer FROM Win32_ComputerSystem");
                foreach (ManagementObject obj in csSearcher.Get())
                {
                    var model = obj["Model"]?.ToString()?.Trim();
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(model)) _computerModel = model;
                    if (!string.IsNullOrEmpty(manufacturer)) _computerManufacturer = manufacturer;
                    break;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 电脑型号获取失败: {ex.Message}");
            }

            try
            {
                using var mbSearcher = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard");
                foreach (ManagementObject obj in mbSearcher.Get())
                {
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim();
                    var product = obj["Product"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(manufacturer) && !string.IsNullOrEmpty(product))
                    {
                        _motherboardName = $"{manufacturer} {product}";
                        break;
                    }
                    else if (!string.IsNullOrEmpty(product))
                    {
                        _motherboardName = product;
                        break;
                    }
                    else if (!string.IsNullOrEmpty(manufacturer))
                    {
                        _motherboardName = manufacturer;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 主板信息获取失败: {ex.Message}");
            }

            try
            {
                using var biosSearcher = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion, ReleaseDate, Manufacturer, SMBIOSMajorVersion, SMBIOSMinorVersion FROM Win32_BIOS");
                foreach (ManagementObject obj in biosSearcher.Get())
                {
                    var version = obj["SMBIOSBIOSVersion"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(version))
                    {
                        _biosVersion = version;
                    }

                    var biosManufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(biosManufacturer)) _biosManufacturer = biosManufacturer;

                    try
                    {
                        var releaseDate = obj["ReleaseDate"];
                        if (releaseDate != null)
                        {
                            var dt = ManagementDateTimeConverter.ToDateTime(releaseDate.ToString()!);
                            _biosDate = dt.ToString("yyyy-MM-dd");
                        }
                    }
                    catch { }

                    break;
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] BIOS信息获取失败: {ex.Message}");
            }

            try
            {
                using var cpuSearcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor");
                foreach (ManagementObject obj in cpuSearcher.Get())
                {
                    var processorId = obj["ProcessorId"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(processorId))
                    {
                        _cpuId = processorId;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] CPU ID获取失败: {ex.Message}");
            }
        }

        private void GetRamStickInfo()
        {
            try
            {
                var sticks = new List<RamStickInfo>();
                using var searcher = new ManagementObjectSearcher("SELECT Capacity, MemoryType, Speed, Manufacturer, DeviceLocator, PartNumber, ConfiguredVoltage, FormFactor, SerialNumber, TotalWidth FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var capacity = obj["Capacity"] != null ? Convert.ToInt64(obj["Capacity"]) : 0;
                    var memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : 0;
                    var speed = obj["Speed"] != null ? Convert.ToUInt32(obj["Speed"]) : 0;
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    var slot = obj["DeviceLocator"]?.ToString()?.Trim() ?? "";
                    var partNumber = obj["PartNumber"]?.ToString()?.Trim() ?? "";
                    var serialNumber = obj["SerialNumber"]?.ToString()?.Trim() ?? "";

                    var voltage = "";
                    try
                    {
                        var v = obj["ConfiguredVoltage"];
                        if (v != null)
                        {
                            var mv = Convert.ToUInt32(v);
                            voltage = mv > 0 ? $"{mv / 1000.0:F2} V" : "";
                        }
                    }
                    catch { }

                    var formFactor = "";
                    try
                    {
                        var ff = obj["FormFactor"];
                        if (ff != null)
                        {
                            var ffVal = Convert.ToUInt16(ff);
                            formFactor = ffVal switch
                            {
                                8 => "DIMM",
                                12 => "SO-DIMM",
                                _ => ffVal > 0 ? $"Type {ffVal}" : ""
                            };
                        }
                    }
                    catch { }

                    var busWidth = "";
                    try
                    {
                        var tw = obj["TotalWidth"];
                        if (tw != null)
                        {
                            var w = Convert.ToUInt16(tw);
                            busWidth = w > 0 ? $"{w}-bit" : "";
                        }
                    }
                    catch { }

                    var capacityGB = capacity / 1024.0 / 1024.0 / 1024.0;
                    string typeStr = FormatHelper.GetMemoryTypeName(memType);

                    sticks.Add(new RamStickInfo
                    {
                        Capacity = capacityGB >= 1024 ? $"{capacityGB / 1024:F1} TB" : $"{capacityGB:F0} GB",
                        Type = typeStr,
                        Speed = speed > 0 ? $"{speed} MHz" : "",
                        Manufacturer = manufacturer,
                        Slot = slot,
                        PartNumber = partNumber,
                        Voltage = voltage,
                        FormFactor = formFactor,
                        SerialNumber = serialNumber,
                        BusWidth = busWidth
                    });
                }

                lock (_sensorLock) { _ramSticks = sticks.ToArray(); }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 内存条信息获取失败: {ex.Message}");
            }
        }

        private void GetAudioDeviceInfo()
        {
            try
            {
                var devices = new List<AudioDeviceInfo>();
                using var searcher = new ManagementObjectSearcher("SELECT Name, Manufacturer, Status FROM Win32_SoundDevice");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString()?.Trim() ?? "";
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    var status = obj["Status"]?.ToString()?.Trim() ?? "";

                    if (!string.IsNullOrEmpty(name))
                    {
                        devices.Add(new AudioDeviceInfo
                        {
                            Name = name,
                            Manufacturer = manufacturer,
                            Status = status
                        });
                    }
                }

                lock (_sensorLock) { _audioDevices = devices.ToArray(); }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 音频设备信息获取失败: {ex.Message}");
            }
        }

        private void GetMonitorInfo()
        {
            try
            {
                var monitors = new List<MonitorInfo>();

                try
                {
                    using var vcSearcher = new ManagementObjectSearcher(
                        "SELECT Caption, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
                    foreach (ManagementObject obj in vcSearcher.Get())
                    {
                        var caption = obj["Caption"]?.ToString()?.Trim() ?? "";
                        if (!string.IsNullOrEmpty(caption) && !caption.Contains("Microsoft Basic Display"))
                        {
                            var resolution = "";
                            try
                            {
                                var hRes = obj["CurrentHorizontalResolution"];
                                var vRes = obj["CurrentVerticalResolution"];
                                if (hRes != null && vRes != null)
                                    resolution = $"{hRes}×{vRes}";
                            }
                            catch { }

                            var refreshRate = 0;
                            try
                            {
                                var rr = obj["CurrentRefreshRate"];
                                if (rr != null) refreshRate = Convert.ToInt32(rr);
                            }
                            catch { }

                            monitors.Add(new MonitorInfo
                            {
                                Name = caption,
                                Manufacturer = "",
                                Resolution = resolution,
                                CurrentResolution = resolution,
                                RefreshRate = refreshRate
                            });
                        }
                    }
                }
                catch { }

                if (monitors.Count == 0)
                {
                    using var searcher = new ManagementObjectSearcher("SELECT Name, MonitorType FROM Win32_DesktopMonitor");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var name = obj["Name"]?.ToString()?.Trim() ?? "";
                        if (!string.IsNullOrEmpty(name))
                        {
                            monitors.Add(new MonitorInfo
                            {
                                Name = name,
                                Manufacturer = "",
                                Resolution = ""
                            });
                        }
                    }
                }

                lock (_sensorLock) { _monitors = monitors.ToArray(); }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 显示器信息获取失败: {ex.Message}");
            }
        }

        private void GetSystemExtraInfo()
        {
            GetDotNetVersion();
            GetSecureBootStatus();
            GetBiosMode();
            GetPowerPlan();
        }

        private void GetDotNetVersion()
        {
            try
            {
                var versions = new List<string>();

                try
                {
                    using var ndpKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
                    if (ndpKey != null)
                    {
                        var release = ndpKey.GetValue("Release");
                        if (release != null)
                        {
                            var rel = Convert.ToInt32(release);
                            var ver = rel switch
                            {
                                >= 533320 => "4.8.1",
                                >= 528040 => "4.8",
                                >= 461808 => "4.7.2",
                                >= 461308 => "4.7.1",
                                >= 460798 => "4.7",
                                >= 394802 => "4.6.2",
                                >= 394254 => "4.6.1",
                                >= 393295 => "4.6",
                                >= 379893 => "4.5.2",
                                >= 378675 => "4.5.1",
                                >= 378389 => "4.5",
                                _ => $"4.{rel}"
                            };
                            versions.Add($".NET Framework {ver}");
                        }
                    }
                }
                catch { }

                try
                {
                    var dotnetKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App");
                    if (dotnetKey != null)
                    {
                        foreach (var verName in dotnetKey.GetSubKeyNames())
                        {
                            if (Version.TryParse(verName, out var v) && v.Major >= 5)
                                versions.Add($".NET {v.Major}.{v.Minor}");
                        }
                    }
                }
                catch { }

                _dotNetVersion = versions.Count > 0 ? string.Join(" | ", versions) : "未知";
            }
            catch (Exception ex)
            {
                LogDebug($"[Registry] 获取.NET版本失败: {ex.Message}");
                _dotNetVersion = "";
            }
        }

        private void GetSecureBootStatus()
        {
            try
            {
                var secureBootKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
                if (secureBootKey != null)
                {
                    var value = secureBootKey.GetValue("UEFISecureBootEnabled");
                    if (value != null)
                    {
                        _secureBootStatus = Convert.ToInt32(value) == 1 ? "已启用" : "已禁用";
                    }
                    else
                    {
                        _secureBootStatus = "不支持";
                    }
                }
                else
                {
                    _secureBootStatus = "不支持";
                }
            }
            catch
            {
                _secureBootStatus = "";
            }
        }

        private void GetBiosMode()
        {
            try
            {
                var firmwareType = 0u;
                if (NativeMethods.GetFirmwareType(ref firmwareType))
                {
                    _biosMode = firmwareType == 2 ? "UEFI" : "Legacy BIOS";
                    return;
                }
            }
            catch { }

            try
            {
                var bootDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
                var efiPath = System.IO.Path.Combine(System.IO.Path.GetPathRoot(bootDir) ?? "C:\\", "EFI");
                if (System.IO.Directory.Exists(efiPath))
                {
                    _biosMode = "UEFI";
                    return;
                }
            }
            catch { }

            _biosMode = "Legacy BIOS";
        }

        private void GetPowerPlan()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\CIMV2\\power",
                    "SELECT ElementName FROM Win32_PowerPlan WHERE IsActive = True");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["ElementName"]?.ToString()?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(name))
                    {
                        _powerPlan = name;
                        break;
                    }
                }
            }
            catch
            {
                try
                {
                    using var process = new System.Diagnostics.Process();
                    process.StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powercfg",
                        Arguments = "/getactivescheme",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };
                    process.Start();
                    var output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit(3000);

                    if (output.Contains("e9a42b02-d5df-448d-aa00-03f14749eb61", StringComparison.OrdinalIgnoreCase))
                        _powerPlan = "卓越性能";
                    else if (output.Contains("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", StringComparison.OrdinalIgnoreCase))
                        _powerPlan = "高性能";
                    else if (output.Contains("a1841308-3541-4fab-bc81-f71556f20b4a", StringComparison.OrdinalIgnoreCase))
                        _powerPlan = "节能";
                    else
                        _powerPlan = "平衡";
                }
                catch { _powerPlan = ""; }
            }
        }

        private void UpdateUptime()
        {
            try
            {
                var tickCount = Environment.TickCount64;
                var totalSeconds = tickCount / 1000;
                var days = (int)(totalSeconds / 86400);
                var hours = (int)((totalSeconds % 86400) / 3600);
                var minutes = (int)((totalSeconds % 3600) / 60);

                if (days > 0)
                {
                    _systemUptime = $"{days}天 {hours}小时 {minutes}分钟";
                }
                else if (hours > 0)
                {
                    _systemUptime = $"{hours}小时 {minutes}分钟";
                }
                else
                {
                    _systemUptime = $"{minutes}分钟";
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 运行时间获取失败: {ex.Message}");
                _systemUptime = "";
            }
        }

        private T? ExecuteWmiQuery<T>(string query, Func<ManagementObject, T> mapper) where T : struct
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                        return mapper(obj);
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 查询失败 ({query}): {ex.Message}");
            }
            return null;
        }

        private T? ExecuteWmiQueryRef<T>(string query, Func<ManagementObject, T> mapper) where T : class
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                        return mapper(obj);
                }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 查询失败 ({query}): {ex.Message}");
            }
            return null;
        }
    }
}

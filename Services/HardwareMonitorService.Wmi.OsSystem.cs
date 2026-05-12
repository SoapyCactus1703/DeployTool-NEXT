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
                            AppConstants.Registry.WindowsNtCurrentVersion,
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
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 虚拟内存大小读取失败: {ex.Message}"); }

                    ParseInstallDate(os["InstallDate"]);
                    break;
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 获取OS信息失败: {ex.Message}");
            }
        }

        private static string AdjustCaptionForWindows11(string caption)
        {
            var build = Registry.GetValue(
                AppConstants.Registry.WindowsNtCurrentVersion,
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
                _logService.LogDiagnostic($"[WMI] 解析安装日期失败: {ex.Message}");
            }
        }

        private void GetOsVersionFromRegistry()
        {
            try
            {
                var build = Registry.GetValue(
                    AppConstants.Registry.WindowsNtCurrentVersion,
                    "CurrentBuild", null)?.ToString();
                var ubr = Registry.GetValue(
                    AppConstants.Registry.WindowsNtCurrentVersion,
                    "UBR", null);

                if (!string.IsNullOrEmpty(build))
                {
                    var ubrStr = ubr != null ? $".{ubr}" : "";
                    _osVersion = $"Build {build}{ubrStr}";
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[Registry] 获取OS版本号失败: {ex.Message}");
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
                _logService.LogDiagnostic($"[WMI] 检查Windows激活状态失败: {ex.Message}");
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
                _logService.LogDiagnostic($"[Registry] 检查Office安装状态失败: {ex.Message}");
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
                _logService.LogDiagnostic($"[WMI] 检查Office激活状态失败: {ex.Message}");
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
                _logService.LogDiagnostic($"[Registry] 检查Office订阅状态失败: {ex.Message}");
            }
            return false;
        }

        private void GetMotherboardInfo()
        {
            QueryComputerSystemInfo();
            QueryBaseBoardInfo();
            QueryBiosInfo();
            QueryCpuIdInfo();
        }

        private void QueryComputerSystemInfo()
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
                _logService.LogDiagnostic($"[WMI] 电脑型号获取失败: {ex.Message}");
            }
        }

        private void QueryBaseBoardInfo()
        {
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
                _logService.LogDiagnostic($"[WMI] 主板信息获取失败: {ex.Message}");
            }
        }

        private void QueryBiosInfo()
        {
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
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] BIOS日期解析失败: {ex.Message}"); }

                    break;
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] BIOS信息获取失败: {ex.Message}");
            }
        }

        private void QueryCpuIdInfo()
        {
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
                _logService.LogDiagnostic($"[WMI] CPU ID获取失败: {ex.Message}");
            }
        }

        private void GetRamStickInfo()
        {
            try
            {
                var sticks = new List<RamStickInfo>();
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in searcher.Get())
                {
                    sticks.Add(BuildRamStickFromObject(obj, _logService));
                }

                lock (_sensorLock) { _ramSticks = sticks.ToArray(); }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 内存条信息获取失败: {ex.Message}");
            }
        }

        private static RamStickInfo BuildRamStickFromObject(ManagementObject obj, ILogService logService)
        {
            var capacity = obj["Capacity"] != null ? Convert.ToInt64(obj["Capacity"]) : 0;
            var memType = 0;
            try { memType = obj["SMBIOSMemoryType"] != null ? Convert.ToUInt16(obj["SMBIOSMemoryType"]) : 0; } catch (Exception ex) { logService.LogDiagnostic($"[WMI] SMBIOSMemoryType读取失败: {ex.Message}"); }
            if (memType == 0)
                memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : 0;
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
            catch (Exception ex) { logService.LogDiagnostic($"[WMI] 内存电压读取失败: {ex.Message}"); }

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
            catch (Exception ex) { logService.LogDiagnostic($"[WMI] 内存FormFactor读取失败: {ex.Message}"); }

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
            catch (Exception ex) { logService.LogDiagnostic($"[WMI] 内存总线宽度读取失败: {ex.Message}"); }

            var capacityGB = capacity / 1024.0 / 1024.0 / 1024.0;
            string typeStr = FormatHelper.GetMemoryTypeName(memType);

            var spec = "";
            if (!string.IsNullOrEmpty(typeStr) && !string.IsNullOrEmpty(formFactor))
                spec = $"{typeStr} {formFactor}";
            else if (!string.IsNullOrEmpty(typeStr))
                spec = typeStr;
            else
                spec = formFactor;

            return new RamStickInfo
            {
                Capacity = capacityGB >= 1024 ? $"{capacityGB / 1024:F1} TB" : $"{capacityGB:F0} GB",
                Type = typeStr,
                Speed = speed > 0 ? $"{speed} MHz" : "",
                Manufacturer = manufacturer,
                Slot = slot,
                PartNumber = partNumber,
                Voltage = voltage,
                FormFactor = formFactor,
                Spec = spec,
                SerialNumber = serialNumber,
                BusWidth = busWidth
            };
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
                _logService.LogDiagnostic($"[WMI] 音频设备信息获取失败: {ex.Message}");
            }
        }

        private static readonly Dictionary<string, string> MonitorVendorMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["DEL"] = "Dell", ["LEN"] = "Lenovo", ["LN1"] = "Lenovo",
            ["ASP"] = "Acer", ["ACI"] = "Acer",
            ["SAM"] = "Samsung", ["SEC"] = "Samsung",
            ["HWP"] = "HP", ["HEI"] = "Hisense", ["TCL"] = "TCL",
            ["SRC"] = "Sharp", ["SHW"] = "Sharp",
            ["PHL"] = "Philips", ["PHI"] = "Philips",
            ["AOC"] = "AOC", ["ENC"] = "EIZO", ["EIZ"] = "EIZO",
            ["BNQ"] = "BenQ", ["APP"] = "Apple", ["VSC"] = "ViewSonic",
            ["MAG"] = "Mag", ["MEI"] = "Panasonic", ["TOS"] = "Toshiba",
            ["FUI"] = "Fujitsu", ["SON"] = "Sony",
            ["LG "] = "LG", ["LGD"] = "LG Display",
            ["CMO"] = "Chimei", ["AUO"] = "AU Optronics",
            ["BOE"] = "BOE", ["CSO"] = "CSOT", ["INL"] = "Innolux",
            ["UGR"] = "UGREEN", ["ASU"] = "ASUS", ["MSI"] = "MSI",
            ["GIG"] = "Gigabyte", ["IVM"] = "Iiyama", ["NAN"] = "Nanao",
            ["NEC"] = "NEC", ["HIL"] = "Haier", ["HMD"] = "Huawei",
            ["HON"] = "Honor", ["XIA"] = "Xiaomi", ["ZTE"] = "ZTE",
            ["TPL"] = "TP-Link", ["VIZ"] = "Vizio"
        };

        private void GetMonitorInfo()
        {
            try
            {
                var monitors = new List<MonitorInfo>();
                var wmiMonitors = GetWmiMonitorIdInfo();

                var vcResolutions = new List<(string Resolution, int RefreshRate)>();
                try
                {
                    using var vcSearcher = new ManagementObjectSearcher(
                        "SELECT CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
                    foreach (ManagementObject obj in vcSearcher.Get())
                    {
                        var resolution = "";
                        try
                        {
                            var hRes = obj["CurrentHorizontalResolution"];
                            var vRes = obj["CurrentVerticalResolution"];
                            if (hRes != null && vRes != null)
                                resolution = $"{hRes}×{vRes}";
                        }
                        catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 分辨率读取失败: {ex.Message}"); }

                        var refreshRate = 0;
                        try
                        {
                            var rr = obj["CurrentRefreshRate"];
                            if (rr != null) refreshRate = Convert.ToInt32(rr);
                        }
                        catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 刷新率读取失败: {ex.Message}"); }

                        vcResolutions.Add((resolution, refreshRate));
                    }
                }
                catch (Exception ex) { _logService.LogDiagnostic($"[WMI] VideoController分辨率查询失败: {ex.Message}"); }

                if (wmiMonitors.Count > 0)
                {
                    for (var i = 0; i < wmiMonitors.Count; i++)
                    {
                        var m = wmiMonitors[i];
                        if (i < vcResolutions.Count)
                        {
                            m.CurrentResolution = vcResolutions[i].Resolution;
                            m.Resolution = vcResolutions[i].Resolution;
                            m.RefreshRate = vcResolutions[i].RefreshRate;
                        }
                        monitors.Add(m);
                    }
                }
                else
                {
                    for (var i = 0; i < vcResolutions.Count; i++)
                    {
                        monitors.Add(new MonitorInfo
                        {
                            Name = $"显示器 {i + 1}",
                            Resolution = vcResolutions[i].Resolution,
                            CurrentResolution = vcResolutions[i].Resolution,
                            RefreshRate = vcResolutions[i].RefreshRate
                        });
                    }

                    if (monitors.Count == 0)
                    {
                        try
                        {
                            using var vcSearcher2 = new ManagementObjectSearcher(
                                "SELECT Caption FROM Win32_VideoController");
                            foreach (ManagementObject obj in vcSearcher2.Get())
                            {
                                var caption = obj["Caption"]?.ToString()?.Trim() ?? "";
                                if (!string.IsNullOrEmpty(caption) && !caption.Contains("Microsoft Basic Display"))
                                    monitors.Add(new MonitorInfo { Name = caption });
                            }
                        }
                        catch (Exception ex) { _logService.LogDiagnostic($"[WMI] VideoController Caption查询失败: {ex.Message}"); }
                    }
                }

                if (monitors.Count == 0)
                {
                    try
                    {
                        using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_DesktopMonitor");
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var name = obj["Name"]?.ToString()?.Trim() ?? "";
                            if (!string.IsNullOrEmpty(name))
                                monitors.Add(new MonitorInfo { Name = name });
                        }
                    }
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] DesktopMonitor查询失败: {ex.Message}"); }
                }

                lock (_sensorLock) { _monitors = monitors.ToArray(); }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 显示器信息获取失败: {ex.Message}");
            }
        }

        private List<MonitorInfo> GetWmiMonitorIdInfo()
        {
            var result = new List<MonitorInfo>();
            try
            {
                using var searcher = new ManagementObjectSearcher("root\\wmi",
                    "SELECT ManufacturerName, UserFriendlyName, SerialNumberID, ProductCodeID FROM WmiMonitorID");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var mfgCode = DecodeUshortArray(obj["ManufacturerName"]);
                    var userFriendly = DecodeUshortArray(obj["UserFriendlyName"]);
                    var serialNumber = DecodeUshortArray(obj["SerialNumberID"]);
                    var productCode = DecodeUshortArray(obj["ProductCodeID"]);

                    var niceVendor = MonitorVendorMap.TryGetValue(mfgCode, out var mapped) ? mapped : mfgCode;
                    var modelName = !string.IsNullOrEmpty(userFriendly)
                        ? userFriendly
                        : (!string.IsNullOrEmpty(mfgCode) ? $"未知型号 ({mfgCode})" : "");

                    result.Add(new MonitorInfo
                    {
                        Name = modelName,
                        Manufacturer = niceVendor,
                        ModelName = modelName,
                        SerialNumber = serialNumber,
                        ProductCode = productCode
                    });
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] WmiMonitorID查询失败: {ex.Message}");
            }
            return result;
        }

        private static string DecodeUshortArray(object? data)
        {
            if (data == null) return "";
            try
            {
                var arr = (ushort[])data;
                return new string(arr.Where(c => c != 0).Select(c => (char)c).ToArray()).Trim();
            }
            catch { return ""; }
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
                catch (Exception ex) { _logService.LogDiagnostic($"[Registry] .NET Framework版本读取失败: {ex.Message}"); }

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
                catch (Exception ex) { _logService.LogDiagnostic($"[Registry] .NET 5+版本读取失败: {ex.Message}"); }

                _dotNetVersion = versions.Count > 0 ? string.Join(" | ", versions) : "未知";
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[Registry] 获取.NET版本失败: {ex.Message}");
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
            catch (Exception ex) { _logService.LogDiagnostic($"[Native] 固件类型检测失败: {ex.Message}"); }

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
            catch (Exception ex) { _logService.LogDiagnostic($"[FS] EFI路径检测失败: {ex.Message}"); }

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
                        FileName = AppConstants.Process.PowerCfg,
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
                _logService.LogDiagnostic($"[WMI] 运行时间获取失败: {ex.Message}");
                _systemUptime = "";
            }
        }
    }
}

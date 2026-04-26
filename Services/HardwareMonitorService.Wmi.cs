using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    public partial class HardwareMonitorService
    {
        private void GetCpuNameFromWmi()
        {
            var result = ExecuteWmiQueryRef(
                "SELECT Name, MaxClockSpeed, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor",
                obj =>
                {
                    var name = obj["Name"]?.ToString()?.Trim();
                    if (string.IsNullOrEmpty(name)) return null!;
                    var maxClock = obj["MaxClockSpeed"] != null ? Convert.ToUInt32(obj["MaxClockSpeed"]) : 0;
                    if (maxClock > 0) Interlocked.Exchange(ref _cpuFrequency, maxClock);
                    if (obj["NumberOfCores"] != null) Volatile.Write(ref _cpuCoreCount, Convert.ToInt32(obj["NumberOfCores"]));
                    if (obj["NumberOfLogicalProcessors"] != null) Volatile.Write(ref _cpuThreadCount, Convert.ToInt32(obj["NumberOfLogicalProcessors"]));
                    return name!;
                });
            if (result != null) _cpuName = result;
        }

        private void GetGpuNameFromWmi()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM, DriverVersion FROM Win32_VideoController");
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

                        gpuList.Add(new GpuInfo
                        {
                            Name = name,
                            MemoryTotal = ram / 1024f / 1024f / 1024f,
                            DriverVersion = driverVersion,
                            IsDiscrete = isDiscrete,
                            Index = index++
                        });

                        LogDebug($"[WMI] GPU{index}: {name}, 显存: {ram / 1024f / 1024f / 1024f:F1} GB, 独立显卡: {isDiscrete}");
                    }
                }

                if (gpuList.Count > 0)
                {
                    lock (_dataLock)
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
                using var searcher = new ManagementObjectSearcher("SELECT Caption, Version, InstallDate, OSArchitecture FROM Win32_OperatingSystem");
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

        private void GetDiskInfo()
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

                _disks = new[]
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
            catch (Exception ex)
            {
                LogDebug($"[WMI] 磁盘信息获取失败: {ex.Message}");
                lock (_dataLock) { _disks = Array.Empty<DiskInfo>(); }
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

                        networks.Add(new NetworkInfo
                        {
                            Name = ni.Name,
                            AdapterName = ni.Description ?? ni.Name,
                            IpAddress = ipv4Address,
                            MacAddress = macAddress,
                            SubnetMask = subnetMask,
                            Gateway = gateway,
                            DownloadSpeed = 0,
                            UploadSpeed = 0
                        });

                        var stats = ni.GetIPv4Statistics();
                        _networkStats[ni.Id] = new NetworkStats
                        {
                            LastBytesReceived = stats.BytesReceived,
                            LastBytesSent = stats.BytesSent,
                            LastUpdate = DateTime.Now
                        };
                    }
                }

                lock (_dataLock) { _networks = networks.ToArray(); }
                _lastNetworkUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 网络信息获取失败: {ex.Message}");
                lock (_dataLock) { _networks = Array.Empty<NetworkInfo>(); }
            }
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

                var updatedNetworks = _networks.Select(n => new NetworkInfo
                {
                    Name = n.Name,
                    AdapterName = n.AdapterName,
                    IpAddress = n.IpAddress,
                    MacAddress = n.MacAddress,
                    SubnetMask = n.SubnetMask,
                    Gateway = n.Gateway,
                    DownloadSpeed = n.DownloadSpeed,
                    UploadSpeed = n.UploadSpeed
                }).ToArray();

                foreach (var ni in currentInterfaces)
                {
                    var networkIndex = Array.FindIndex(updatedNetworks, n => n.Name == ni.Name);
                    if (networkIndex < 0) continue;

                    var stats = ni.GetIPv4Statistics();

                    if (_networkStats.TryGetValue(ni.Id, out var networkStat))
                    {
                        var timeDiff = (now - networkStat.LastUpdate).TotalSeconds;
                        if (timeDiff > 0)
                        {
                            var receivedDiff = stats.BytesReceived - networkStat.LastBytesReceived;
                            var sentDiff = stats.BytesSent - networkStat.LastBytesSent;

                            var oldNet = updatedNetworks[networkIndex];
                            updatedNetworks[networkIndex] = new NetworkInfo
                            {
                                Name = oldNet.Name,
                                AdapterName = oldNet.AdapterName,
                                IpAddress = oldNet.IpAddress,
                                MacAddress = oldNet.MacAddress,
                                SubnetMask = oldNet.SubnetMask,
                                Gateway = oldNet.Gateway,
                                DownloadSpeed = receivedDiff >= 0 ? (float)(receivedDiff / timeDiff) : oldNet.DownloadSpeed,
                                UploadSpeed = sentDiff >= 0 ? (float)(sentDiff / timeDiff) : oldNet.UploadSpeed
                            };
                        }

                        networkStat.LastBytesReceived = stats.BytesReceived;
                        networkStat.LastBytesSent = stats.BytesSent;
                        networkStat.LastUpdate = now;
                    }
                }

                lock (_dataLock) { _networks = updatedNetworks; }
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
                using var biosSearcher = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS");
                foreach (ManagementObject obj in biosSearcher.Get())
                {
                    var version = obj["SMBIOSBIOSVersion"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(version))
                    {
                        _biosVersion = version;
                        break;
                    }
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
                using var searcher = new ManagementObjectSearcher("SELECT Capacity, MemoryType, Speed, Manufacturer, DeviceLocator, PartNumber FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var capacity = obj["Capacity"] != null ? Convert.ToInt64(obj["Capacity"]) : 0;
                    var memType = obj["MemoryType"] != null ? Convert.ToUInt16(obj["MemoryType"]) : 0;
                    var speed = obj["Speed"] != null ? Convert.ToUInt32(obj["Speed"]) : 0;
                    var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "";
                    var slot = obj["DeviceLocator"]?.ToString()?.Trim() ?? "";
                    var partNumber = obj["PartNumber"]?.ToString()?.Trim() ?? "";

                    var capacityGB = capacity / 1024.0 / 1024.0 / 1024.0;
                    string typeStr = FormatHelper.GetMemoryTypeName(memType);

                    sticks.Add(new RamStickInfo
                    {
                        Capacity = capacityGB >= 1024 ? $"{capacityGB / 1024:F1} TB" : $"{capacityGB:F0} GB",
                        Type = typeStr,
                        Speed = speed > 0 ? $"{speed} MHz" : "",
                        Manufacturer = manufacturer,
                        Slot = slot,
                        PartNumber = partNumber
                    });
                }

                lock (_dataLock) { _ramSticks = sticks.ToArray(); }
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

                lock (_dataLock) { _audioDevices = devices.ToArray(); }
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

                if (monitors.Count == 0)
                {
                    using var searcher2 = new ManagementObjectSearcher("SELECT Caption FROM Win32_VideoController");
                    foreach (ManagementObject obj in searcher2.Get())
                    {
                        var caption = obj["Caption"]?.ToString()?.Trim() ?? "";
                        if (!string.IsNullOrEmpty(caption) && !caption.Contains("Microsoft Basic Display"))
                        {
                            monitors.Add(new MonitorInfo
                            {
                                Name = caption,
                                Manufacturer = "",
                                Resolution = ""
                            });
                        }
                    }
                }

                lock (_dataLock) { _monitors = monitors.ToArray(); }
            }
            catch (Exception ex)
            {
                LogDebug($"[WMI] 显示器信息获取失败: {ex.Message}");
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

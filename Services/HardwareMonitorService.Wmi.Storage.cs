using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.Versioning;
using Microsoft.Win32;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class HardwareMonitorService
    {
        private static string DetermineRealInterfaceType(string wmiInterfaceType, string pnpDeviceId, ILogService logService)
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
            catch (Exception ex) { logService.LogDiagnostic($"[WMI] 磁盘接口类型检测失败: {ex.Message}"); }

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

                QueryDiskDriveInfo(diskDict, diskIndexMap);
                GetSmartStatus(diskDict);
                BuildPartitionInfoForDisk(diskDict, diskIndexMap);
                CalculateDiskUsage(diskDict);
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 磁盘信息获取失败: {ex.Message}");
                lock (_sensorLock) { _disks = BuildFallbackDiskInfo(); }
            }
        }

        private void CalculateDiskUsage(Dictionary<string, DiskInfo> diskDict)
        {
            var result = diskDict.Values.Where(d => d.TotalSize > 0).OrderBy(d => d.DeviceId).ToArray();

            if (result.Length == 0)
            {
                result = BuildFallbackDiskInfo();
            }

            lock (_sensorLock) { _disks = result; }
        }

        private void QueryDiskDriveInfo(Dictionary<string, DiskInfo> diskDict, Dictionary<int, DiskInfo> diskIndexMap)
        {
            using var diskSearcher = new ManagementObjectSearcher(
                "SELECT Model, SerialNumber, InterfaceType, MediaType, FirmwareRevision, Size, Partitions, DeviceID, Index, PNPDeviceID FROM Win32_DiskDrive");
            foreach (ManagementObject obj in diskSearcher.Get())
            {
                var disk = BuildDiskInfoFromDrive(obj);
                var index = obj["Index"] != null ? Convert.ToInt32(obj["Index"]) : -1;

                diskDict[disk.DeviceId] = disk;
                if (index >= 0) diskIndexMap[index] = disk;
            }
        }

        private DiskInfo BuildDiskInfoFromDrive(ManagementObject obj)
        {
            var model = obj["Model"]?.ToString()?.Trim() ?? "未知磁盘";
            var serialNumber = obj["SerialNumber"]?.ToString()?.Trim() ?? "";
            var interfaceType = obj["InterfaceType"]?.ToString()?.Trim() ?? "";
            var mediaType = obj["MediaType"]?.ToString()?.Trim() ?? "";
            var firmwareRevision = obj["FirmwareRevision"]?.ToString()?.Trim() ?? "";
            var size = obj["Size"] != null ? Convert.ToInt64(obj["Size"]) : 0L;
            var partitions = obj["Partitions"] != null ? Convert.ToInt32(obj["Partitions"]) : 0;
            var deviceId = obj["DeviceID"]?.ToString()?.Trim() ?? "";
            var pnpDeviceId = obj["PNPDeviceID"]?.ToString()?.Trim() ?? "";

            return new DiskInfo
            {
                Name = model,
                Model = model,
                SerialNumber = serialNumber,
                InterfaceType = DetermineRealInterfaceType(interfaceType, pnpDeviceId, _logService),
                MediaType = mediaType,
                FirmwareRevision = firmwareRevision,
                TotalSize = size,
                UsedSize = 0,
                PartitionCount = partitions,
                DeviceId = deviceId,
                PnpDeviceId = pnpDeviceId,
                SmartStatus = ""
            };
        }

        private void BuildPartitionInfoForDisk(Dictionary<string, DiskInfo> diskDict, Dictionary<int, DiskInfo> diskIndexMap)
        {
            var partitionList = QueryPartitionLogicalDiskInfo();

            AssignPartitionsToDisks(partitionList, diskIndexMap);
            AssignUnassignedDrives(diskDict);
        }

        private List<(int DiskIndex, PartitionInfo Partition)> QueryPartitionLogicalDiskInfo()
        {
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
                        catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 分区逻辑磁盘查询失败: {ex.Message}"); }
                    }
                }
            }

            return partitionList;
        }

        private static void AssignPartitionsToDisks(List<(int DiskIndex, PartitionInfo Partition)> partitionList, Dictionary<int, DiskInfo> diskIndexMap)
        {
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
        }

        private static void AssignUnassignedDrives(Dictionary<string, DiskInfo> diskDict)
        {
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
                _logService.LogDiagnostic($"[WMI] SMART状态获取失败: {ex.Message}");
            }
        }

        private void GetNetworkInfo()
        {
            try
            {
                var allInterfaces = DetermineNetworkType();
                QueryNetworkWmiInfo(out var wmiNetDict, out var wmiIpDict);
                var networks = BuildNetworkInfoFromAdapter(allInterfaces, wmiNetDict, wmiIpDict);

                lock (_networkLock) { _networks = networks.ToArray(); }
                _lastNetworkUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 网络信息获取失败: {ex.Message}");
                lock (_networkLock) { _networks = Array.Empty<NetworkInfo>(); }
            }
        }

        private List<NetworkInterface> DetermineNetworkType()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                             ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                             ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .ToList();
        }

        private void QueryNetworkWmiInfo(
            out Dictionary<string, (string DriverVersion, long Speed, bool DhcpEnabled, string DnsServers)> wmiNetDict,
            out Dictionary<string, (bool DhcpEnabled, string DnsServers)> wmiIpDict)
        {
            wmiNetDict = new Dictionary<string, (string DriverVersion, long Speed, bool DhcpEnabled, string DnsServers)>();
            wmiIpDict = new Dictionary<string, (bool DhcpEnabled, string DnsServers)>();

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
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 网络适配器查询失败: {ex.Message}"); }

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
                    catch (Exception ex) { _logService.LogDiagnostic($"[WMI] DNS服务器查询失败: {ex.Message}"); }
                    if (!string.IsNullOrEmpty(settingId))
                        wmiIpDict[settingId] = (dhcp, dns);
                }
            }
            catch (Exception ex) { _logService.LogDiagnostic($"[WMI] 网络适配器配置查询失败: {ex.Message}"); }
        }

        private List<NetworkInfo> BuildNetworkInfoFromAdapter(
            List<NetworkInterface> allInterfaces,
            Dictionary<string, (string DriverVersion, long Speed, bool DhcpEnabled, string DnsServers)> wmiNetDict,
            Dictionary<string, (bool DhcpEnabled, string DnsServers)> wmiIpDict)
        {
            var networks = new List<NetworkInfo>();

            foreach (var ni in allInterfaces)
            {
                var ipProps = ni.GetIPProperties();
                var ipv4Address = ipProps.UnicastAddresses
                    .FirstOrDefault(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                    .Address.ToString();

                if (!string.IsNullOrEmpty(ipv4Address))
                {
                    var networkInfo = BuildSingleNetworkInfo(ni, ipProps, ipv4Address, wmiNetDict, wmiIpDict);
                    networks.Add(networkInfo);

                    var stats = ni.GetIPv4Statistics();
                    _networkStats[ni.Id ?? ""] = new NetworkStats
                    {
                        LastBytesReceived = stats.BytesReceived,
                        LastBytesSent = stats.BytesSent,
                        LastUpdate = DateTime.Now
                    };
                }
            }

            return networks;
        }

        private static NetworkInfo BuildSingleNetworkInfo(
            NetworkInterface ni,
            System.Net.NetworkInformation.IPInterfaceProperties ipProps,
            string ipv4Address,
            Dictionary<string, (string DriverVersion, long Speed, bool DhcpEnabled, string DnsServers)> wmiNetDict,
            Dictionary<string, (bool DhcpEnabled, string DnsServers)> wmiIpDict)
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

            return new NetworkInfo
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
            };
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
                _logService.LogDiagnostic($"[Network] 更新网络速度失败: {ex.Message}");
            }
        }
    }
}

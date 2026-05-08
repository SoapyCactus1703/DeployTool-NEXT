using System;
using System.Collections.Generic;
using System.Linq;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class SdioLogParser
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;

        public SdioLogParser(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;
        }

        public SdioScanResult ParseLog(string logPath)
        {
            var result = new SdioScanResult();

            try
            {
                var gbkEncoding = System.Text.Encoding.GetEncoding(_appConfigProvider.SdioEncoding);
                var lines = System.IO.File.ReadAllLines(logPath, gbkEncoding);
                ParseDevicesFromLog(lines, result);
            }
            catch (Exception ex)
            {
                _logService.LogError($"解析SDIO日志失败: {ex.Message}");
            }

            return result;
        }

        public void ParseDevicesFromLog(string[] lines, SdioScanResult result)
        {
            var managerDevices = ParseManagerSection(lines);
            var seenHwids = new HashSet<string>();
            var seenNames = new HashSet<string>();

            var i = 0;
            while (i < lines.Length)
            {
                if (lines[i].Trim() == AppConstants.SdioParsing.DeviceInfoMarker)
                {
                    var device = ParseDeviceInfo(lines, ref i);

                    if (device == null || string.IsNullOrEmpty(device.Name))
                        continue;

                    var nameKey = $"{device.Name}|{device.Manufacturer}";
                    if (!string.IsNullOrEmpty(device.HwidReg))
                    {
                        if (!seenHwids.Add(device.HwidReg))
                            continue;
                        seenNames.Add(nameKey);
                    }
                    else
                    {
                        if (!seenNames.Add(nameKey))
                            continue;
                    }

                    var managerMatch = managerDevices.FirstOrDefault(d =>
                        d.HwidReg == device.HwidReg ||
                        (d.Name == device.Name && d.Manufacturer == device.Manufacturer));

                    if (managerMatch != null)
                    {
                        device.MatchType = managerMatch.MatchType;
                        if (managerMatch.BetterDriver != null)
                        {
                            device.BetterDriver = managerMatch.BetterDriver;
                        }
                    }
                    else
                    {
                        device.MatchType = DriverMatchType.CurrentIsBest;
                    }

                    if (IsSignificantDevice(device))
                    {
                        result.Devices.Add(device);
                    }
                }
                else
                {
                    i++;
                }
            }

            var sorted = result.Devices.OrderBy(d => d.MatchType == DriverMatchType.NotInstalled ? 0
                : d.MatchType == DriverMatchType.BetterMatch ? 1 : 2)
                .ThenBy(d => d.Name)
                .ToList();
            result.Devices.Clear();
            foreach (var d in sorted)
                result.Devices.Add(d);
        }

        private List<SdioDeviceInfo> ParseManagerSection(string[] lines)
        {
            var devices = new List<SdioDeviceInfo>();

            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim() == AppConstants.SdioParsing.ManagerPrintStart)
                {
                    i++;
                    while (i < lines.Length && !lines[i].Trim().StartsWith(AppConstants.SdioParsing.ManagerPrintEnd))
                    {
                        if (lines[i].Trim() == AppConstants.SdioParsing.DeviceInfoMarker)
                        {
                            var device = ParseDeviceInfo(lines, ref i);
                            if (device != null)
                            {
                                device.MatchType = DriverMatchType.NotInstalled;

                                while (i < lines.Length)
                                {
                                    var line = lines[i].Trim();
                                    if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith(AppConstants.SdioParsing.ManagerPrintEnd))
                                        break;

                                    if (line.StartsWith("$"))
                                    {
                                        i++;
                                        continue;
                                    }

                                    if (line.Contains("|") && !line.StartsWith("altsectscore"))
                                    {
                                        var betterDriver = ParseMatcherLine(line);
                                        if (betterDriver != null)
                                        {
                                            device.BetterDriver = betterDriver;
                                            device.MatchType = DriverMatchType.BetterMatch;
                                        }
                                        i++;
                                        continue;
                                    }

                                    i++;
                                }

                                devices.Add(device);
                            }
                        }
                        else
                        {
                            i++;
                        }
                    }
                    break;
                }
            }

            return devices;
        }

        private SdioDeviceInfo? ParseDeviceInfo(string[] lines, ref int i)
        {
            var device = new SdioDeviceInfo();
            i++;

            while (i < lines.Length)
            {
                var line = lines[i];

                if (line.Trim() == AppConstants.SdioParsing.DeviceInfoMarker || line.Trim() == AppConstants.SdioParsing.DriverInfoMarker || line.Trim() == AppConstants.SdioParsing.HardwareIdMarker || line.Trim() == AppConstants.SdioParsing.CompatibleIdMarker)
                    break;

                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("Name:"))
                    device.Name = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Status:"))
                {
                    device.Status = trimmed.Substring(7).Trim();
                    device.DeviceStatus = ParseDeviceStatus(device.Status);
                }
                else if (trimmed.StartsWith("Manufacturer:"))
                    device.Manufacturer = trimmed.Substring(13).Trim();
                else if (trimmed.StartsWith("HWID_reg"))
                    device.HwidReg = trimmed.Substring(8).Trim();
                else if (trimmed.StartsWith("Class:"))
                    device.Class = trimmed.Substring(6).Trim();
                else if (trimmed.StartsWith("ConfigFlags:"))
#pragma warning disable CS0618
                    device.ConfigFlags = trimmed.Substring(11).Trim();
#pragma warning restore CS0618

                i++;
            }

            if (i < lines.Length && lines[i].Trim() == AppConstants.SdioParsing.DriverInfoMarker)
            {
                device.CurrentDriver = ParseDriverInfo(lines, ref i);
            }

            while (i < lines.Length)
            {
                var line = lines[i].Trim();
                if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith("{") || line.StartsWith("}"))
                {
                    if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith("{") || line.StartsWith("}"))
                        break;
                }
                i++;
            }

            return string.IsNullOrEmpty(device.Name) ? null : device;
        }

        private SdioDriverInfo ParseDriverInfo(string[] lines, ref int i)
        {
            var driver = new SdioDriverInfo();
            i++;

            while (i < lines.Length)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();

                if (trimmed == AppConstants.SdioParsing.HardwareIdMarker || trimmed == AppConstants.SdioParsing.DeviceInfoMarker || trimmed == AppConstants.SdioParsing.DriverInfoMarker || trimmed == AppConstants.SdioParsing.CompatibleIdMarker)
                    break;

                if (trimmed.StartsWith("Name:"))
                    driver.Name = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Provider:"))
                    driver.Provider = trimmed.Substring(9).Trim();
                else if (trimmed.StartsWith("Date:"))
                    driver.Date = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Version:"))
                    driver.Version = trimmed.Substring(8).Trim();
                else if (trimmed.StartsWith("HWID:"))
                    driver.Hwid = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("inf:"))
                    driver.Inf = trimmed.Substring(4).Trim();
                else if (trimmed.StartsWith("Score:"))
#pragma warning disable CS0618
                    driver.Score = trimmed.Substring(6).Trim();
                else if (trimmed.StartsWith("Signat:"))
                    driver.Signat = trimmed.Substring(7).Trim();
#pragma warning restore CS0618

                i++;
            }

            return driver;
        }

        private SdioDriverInfo? ParseMatcherLine(string line)
        {
            var parts = line.Split('|');
            if (parts.Length < 14) return null;

            try
            {
                return new SdioDriverInfo
                {
#pragma warning disable CS0618
                    Score = parts[1].Trim(),
#pragma warning restore CS0618
                    Date = parts[2].Trim(),
#pragma warning disable CS0618
                    DrvSection = parts[6].Trim(),
                    PackName = parts[7].Trim(),
#pragma warning restore CS0618
                    Inf = parts[9].Trim(),
                    Provider = parts[10].Trim(),
                    Version = parts[11].Trim(),
                    Hwid = parts[12].Trim(),
                    Name = parts[13].Trim()
                };
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"解析匹配行失败: {ex.Message}");
                return null;
            }
        }

        public static bool IsSignificantDevice(SdioDeviceInfo device)
        {
            var hwid = device.CurrentDriver?.Hwid ?? device.HwidReg;
            foreach (var prefix in AppConstants.SdioParsing.SkipHwidPrefixes)
            {
                if (hwid.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            var name = device.CurrentDriver?.Name ?? device.Name;
            foreach (var skip in AppConstants.SdioParsing.SkipNames)
            {
                if (name.Contains(skip, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private static DriverDeviceStatus ParseDeviceStatus(string status)
        {
            if (status.Contains("running", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Running;
            if (status.Contains("Not Installed", StringComparison.OrdinalIgnoreCase) ||
                status.Contains("No driver", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.NotInstalled;
            if (status.Contains("problem", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Problem;
            if (status.Contains("stopped", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Stopped;
            return DriverDeviceStatus.Unknown;
        }
    }
}

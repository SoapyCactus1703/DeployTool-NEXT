using System;
using System.Management;
using System.Runtime.Versioning;
using System.Threading;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface ICpuDetectionService
    {
        CpuInfo GetCpuInfo();
        IntelDriverSupport CheckIntelDriverSupport();
    }

    [SupportedOSPlatform("windows")]
    public class CpuDetectionService : ICpuDetectionService
    {
        private readonly IAppConfigProvider _appConfigProvider;
        private readonly Lazy<CpuInfo> _lazyCpuInfo;
        private readonly Lazy<IntelDriverSupport> _lazyDriverSupport;

        public CpuDetectionService(IAppConfigProvider appConfigProvider)
        {
            _appConfigProvider = appConfigProvider;
            _lazyCpuInfo = new Lazy<CpuInfo>(DetectCpuInfo, LazyThreadSafetyMode.ExecutionAndPublication);
            _lazyDriverSupport = new Lazy<IntelDriverSupport>(DetectIntelDriverSupport, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        public CpuInfo GetCpuInfo() => _lazyCpuInfo.Value;

        public IntelDriverSupport CheckIntelDriverSupport() => _lazyDriverSupport.Value;

        private CpuInfo DetectCpuInfo()
        {
            var cpuInfo = new CpuInfo { Manufacturer = "Unknown", Generation = 0 };

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (var obj in searcher.Get())
                {
                    cpuInfo.Name = obj["Name"]?.ToString() ?? "";
                    cpuInfo.Manufacturer = obj["Manufacturer"]?.ToString() ?? "";

                    if (cpuInfo.Manufacturer.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cpuInfo.Generation = DetectIntelGeneration(cpuInfo.Name);
                    }
                    break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CPU] 获取CPU信息失败: {ex.Message}");
            }

            return cpuInfo;
        }

        private int DetectIntelGeneration(string cpuName)
        {
            if (string.IsNullOrEmpty(cpuName)) return 0;

            if (cpuName.Contains("Xeon", StringComparison.OrdinalIgnoreCase))
            {
                return DetectXeonGeneration(cpuName);
            }

            var dashIndex = cpuName.IndexOf('-');
            if (dashIndex > 0)
            {
                var afterDash = cpuName.Substring(dashIndex + 1);
                if (afterDash.Length >= 4 && int.TryParse(afterDash.Substring(0, 4), out var modelNum))
                {
                    return modelNum / 1000;
                }
            }

            return 0;
        }

        private int DetectXeonGeneration(string cpuName)
        {
            if (cpuName.Contains(" v6", StringComparison.OrdinalIgnoreCase)) return 7;
            if (cpuName.Contains(" v5", StringComparison.OrdinalIgnoreCase)) return 6;
            if (cpuName.Contains(" v4", StringComparison.OrdinalIgnoreCase)) return 5;
            if (cpuName.Contains(" v3", StringComparison.OrdinalIgnoreCase)) return 4;
            if (cpuName.Contains(" v2", StringComparison.OrdinalIgnoreCase)) return 3;
            if (cpuName.Contains(" v1", StringComparison.OrdinalIgnoreCase)) return 2;

            if (cpuName.Contains(" Platinum ", StringComparison.OrdinalIgnoreCase) ||
                cpuName.Contains(" Gold ", StringComparison.OrdinalIgnoreCase) ||
                cpuName.Contains(" Silver ", StringComparison.OrdinalIgnoreCase) ||
                cpuName.Contains(" Bronze ", StringComparison.OrdinalIgnoreCase))
            {
                var match = System.Text.RegularExpressions.Regex.Match(cpuName, @"[A-Za-z]+\s+(\d{4})");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var modelNum))
                {
                    return modelNum / 1000;
                }
            }

            if (cpuName.Contains(" W-", StringComparison.OrdinalIgnoreCase))
            {
                var match = System.Text.RegularExpressions.Regex.Match(cpuName, @"W-(\d{4})");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var modelNum))
                {
                    return modelNum / 1000;
                }
            }

            return 0;
        }

        private IntelDriverSupport DetectIntelDriverSupport()
        {
            var cpuInfo = GetCpuInfo();
            var support = new IntelDriverSupport
            {
                CpuName = cpuInfo.Name,
                IsIntel = cpuInfo.Manufacturer.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0,
                Generation = cpuInfo.Generation
            };

            if (!support.IsIntel)
            {
                support.SupportStatus = IntelDriverStatus.NotIntel;
                support.StatusMessage = "当前CPU不是Intel，不支持Intel显卡驱动";
                return support;
            }

            if (cpuInfo.Generation >= 3 && cpuInfo.Generation <= 5)
            {
                support.SupportStatus = IntelDriverStatus.Supported;
                support.StatusMessage = $"Intel第{cpuInfo.Generation}代处理器，支持3-5代驱动";
                support.RecommendedDriver = _appConfigProvider.Intel3To5Gen;
            }
            else if (cpuInfo.Generation >= 6 && cpuInfo.Generation <= 12)
            {
                support.SupportStatus = IntelDriverStatus.Supported;
                support.StatusMessage = $"Intel第{cpuInfo.Generation}代处理器，支持6-12代驱动";
                support.RecommendedDriver = _appConfigProvider.Intel6To12GenKey;
            }
            else if (cpuInfo.Generation > 0)
            {
                support.SupportStatus = IntelDriverStatus.OutOfRange;
                support.StatusMessage = $"Intel第{cpuInfo.Generation}代处理器，驱动不在支持范围";
            }
            else
            {
                support.SupportStatus = IntelDriverStatus.Unknown;
                support.StatusMessage = "无法识别Intel处理器代数";
            }

            return support;
        }
    }
}

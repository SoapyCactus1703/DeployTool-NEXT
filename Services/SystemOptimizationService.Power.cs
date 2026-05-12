using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.Versioning;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class SystemOptimizationService
    {
        public async Task SetPowerPlanAsync(string powerPlan, CancellationToken ct = default)
        {
            await _logService.SafeExecuteAsync(async () =>
            {
                var guid = powerPlan.ToLower() switch
                {
                    "ultimate performance" => AppConstants.PowerPlan.UltimatePerformance,
                    "high performance" => AppConstants.PowerPlan.HighPerformance,
                    "power saver" => AppConstants.PowerPlan.PowerSaver,
                    _ => AppConstants.PowerPlan.Balanced
                };

                await RunProcessAsync(AppConstants.Process.PowerCfg, $"/setactive {guid}", ct: ct).ConfigureAwait(false);
            }, "设置电源计划", ct).ConfigureAwait(false);
        }

        public async Task SetPowerPlanByGuidAsync(string guid, CancellationToken ct = default)
        {
            await _logService.SafeExecuteAsync(async () =>
            {
                await RunProcessAsync(AppConstants.Process.PowerCfg, $"/setactive {guid}", ct: ct).ConfigureAwait(false);
            }, "设置电源计划", ct).ConfigureAwait(false);
        }

        public async Task<List<PowerPlanInfo>> GetAvailablePowerPlansAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                var plans = new List<PowerPlanInfo>();

                try
                {
                    using var searcher = new ManagementObjectSearcher(
                        "root\\CIMV2\\power", "SELECT InstanceID, ElementName FROM Win32_PowerPlan");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var instanceId = obj["InstanceID"]?.ToString()?.Trim() ?? "";
                        var name = obj["ElementName"]?.ToString()?.Trim() ?? "";
                        var guid = ExtractGuidFromInstanceId(instanceId);
                        if (!string.IsNullOrEmpty(guid) && !string.IsNullOrEmpty(name))
                        {
                            var displayName = GetLocalizedDisplayName(name);
                            plans.Add(new PowerPlanInfo(guid, name, displayName));
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logService.LogWarning($"WMI查询电源计划失败: {ex.Message}");
                }

                if (plans.Count == 0)
                {
                    try
                    {
                        var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/list", ct).ConfigureAwait(false);
                        var matches = Regex.Matches(output, @"(?:Power Scheme GUID|电源方案 GUID):\s*([a-fA-F0-9\-]+)\s+\((.+?)\)", RegexOptions.IgnoreCase);
                        foreach (Match match in matches)
                        {
                            var guid = match.Groups[1].Value;
                            var name = match.Groups[2].Value.Trim();
                            var displayName = GetLocalizedDisplayName(name);
                            plans.Add(new PowerPlanInfo(guid, name, displayName));
                        }
                    }
                    catch (Exception ex)
                    {
                        _logService.LogWarning($"powercfg查询电源计划失败: {ex.Message}");
                    }
                }

                if (plans.Count == 0)
                {
                    plans.Add(new PowerPlanInfo(AppConstants.PowerPlan.Balanced, "Balanced", "平衡"));
                }

                return plans;
            }, "获取电源计划列表", new List<PowerPlanInfo> { new(AppConstants.PowerPlan.Balanced, "Balanced", "平衡") }, ct)
            .ConfigureAwait(false) ?? new List<PowerPlanInfo> { new(AppConstants.PowerPlan.Balanced, "Balanced", "平衡") };
        }

        private static string GetLocalizedDisplayName(string englishName)
        {
            return englishName.ToLowerInvariant() switch
            {
                "ultimate performance" => "卓越性能",
                "high performance" => "高性能",
                "power saver" => "节能",
                "balanced" => "平衡",
                _ => englishName
            };
        }

        private static string ExtractGuidFromInstanceId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return "";
            var match = Regex.Match(instanceId, @"\{([a-fA-F0-9\-]+)\}");
            return match.Success ? match.Groups[1].Value : "";
        }

        public async Task<string> GetCurrentPowerPlanGuidAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                try
                {
                    using var searcher = new ManagementObjectSearcher(
                        "root\\CIMV2\\power", "SELECT InstanceID FROM Win32_PowerPlan WHERE IsActive = True");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var instanceId = obj["InstanceID"]?.ToString()?.Trim();
                        var guid = ExtractGuidFromInstanceId(instanceId ?? "");
                        if (!string.IsNullOrEmpty(guid))
                            return guid;
                    }
                }
                catch (Exception ex) { _logService.LogInfo($"[WMI] 电源计划WMI查询失败: {ex.Message}"); }

                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/getactivescheme", ct).ConfigureAwait(false);
                var match = Regex.Match(output, @"(?:Power Scheme GUID|电源方案 GUID):\s*([a-fA-F0-9\-]+)", RegexOptions.IgnoreCase);
                return match.Success ? match.Groups[1].Value : AppConstants.PowerPlan.Balanced;
            }, "获取电源计划", AppConstants.PowerPlan.Balanced, ct).ConfigureAwait(false) ?? AppConstants.PowerPlan.Balanced;
        }

        public async Task SetHibernateAsync(bool enabled, CancellationToken ct = default)
        {
            var opName = enabled ? "启用休眠" : "禁用休眠";
            await _logService.SafeExecuteAsync(async () =>
            {
                var arg = enabled ? "/hibernate on" : "/hibernate off";
                await RunProcessAsync(AppConstants.Process.PowerCfg, arg, runAs: true, ct: ct).ConfigureAwait(false);
            }, opName, ct).ConfigureAwait(false);
        }

        public async Task<bool> IsHibernateEnabledAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/a", ct).ConfigureAwait(false);

                return output.Contains(AppConstants.Hibernate.EnabledChinese, StringComparison.OrdinalIgnoreCase) ||
                       (!output.Contains(AppConstants.Hibernate.NotEnabledEnglish, StringComparison.OrdinalIgnoreCase) &&
                        output.Contains(AppConstants.Hibernate.HiberfileSizeEnglish, StringComparison.OrdinalIgnoreCase));
            }, "查询休眠状态", false, ct).ConfigureAwait(false) || false;
        }

        private static async Task<string> RunProcessWithOutputAsync(string fileName, string arguments, CancellationToken ct = default)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.GetEncoding(936),
                StandardErrorEncoding = Encoding.GetEncoding(936)
            };

            using var process = System.Diagnostics.Process.Start(startInfo)
                ?? throw new InvalidOperationException($"无法启动进程: {fileName}");

            var outputTask = process.StandardOutput.ReadToEndAsync(ct);
            var errorTask = process.StandardError.ReadToEndAsync(ct);

            await process.WaitForExitAsync(ct);

            var output = await outputTask;
            var error = await errorTask;
            return output;
        }
    }
}

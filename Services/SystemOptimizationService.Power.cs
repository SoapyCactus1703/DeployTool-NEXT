using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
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
                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/list", ct).ConfigureAwait(false);
                var plans = new List<PowerPlanInfo>();

                var matches = Regex.Matches(output, @"Power Scheme GUID:\s*([a-fA-F0-9\-]+)\s+\((.+?)\)", RegexOptions.IgnoreCase);
                foreach (Match match in matches)
                {
                    var guid = match.Groups[1].Value;
                    var name = match.Groups[2].Value.Trim();
                    var displayName = GetLocalizedDisplayName(name);
                    plans.Add(new PowerPlanInfo(guid, name, displayName));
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

        public async Task<string> GetCurrentPowerPlanAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/getactivescheme", ct).ConfigureAwait(false);

                if (output.Contains(AppConstants.PowerPlan.UltimatePerformance, StringComparison.OrdinalIgnoreCase))
                    return "Ultimate Performance";

                if (output.Contains(AppConstants.PowerPlan.HighPerformance, StringComparison.OrdinalIgnoreCase))
                    return "High Performance";

                if (output.Contains(AppConstants.PowerPlan.PowerSaver, StringComparison.OrdinalIgnoreCase))
                    return "Power Saver";

                return "Balanced";
            }, "获取电源计划", "Balanced", ct).ConfigureAwait(false) ?? "Balanced";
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
    }
}

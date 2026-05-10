using System;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;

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

                return output.Contains("休眠已启用", StringComparison.OrdinalIgnoreCase) ||
                       (!output.Contains("Hibernation has not been enabled", StringComparison.OrdinalIgnoreCase) &&
                        output.Contains("The hiberfile size", StringComparison.OrdinalIgnoreCase));
            }, "查询休眠状态", false, ct).ConfigureAwait(false) || false;
        }
    }
}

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
            try
            {
                var guid = powerPlan.ToLower() switch
                {
                    "ultimate performance" => AppConstants.PowerPlan.UltimatePerformance,
                    "high performance" => AppConstants.PowerPlan.HighPerformance,
                    "power saver" => AppConstants.PowerPlan.PowerSaver,
                    _ => AppConstants.PowerPlan.Balanced
                };

                await RunProcessAsync(AppConstants.Process.PowerCfg, $"/setactive {guid}", ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"设置电源计划失败: {ex.Message}");
            }
        }

        public async Task<string> GetCurrentPowerPlanAsync(CancellationToken ct = default)
        {
            try
            {
                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/getactivescheme", ct).ConfigureAwait(false);

                if (output.Contains(AppConstants.PowerPlan.UltimatePerformance, StringComparison.OrdinalIgnoreCase))
                    return "Ultimate Performance";

                if (output.Contains(AppConstants.PowerPlan.HighPerformance, StringComparison.OrdinalIgnoreCase))
                    return "High Performance";

                if (output.Contains(AppConstants.PowerPlan.PowerSaver, StringComparison.OrdinalIgnoreCase))
                    return "Power Saver";

                return "Balanced";
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"获取电源计划失败: {ex.Message}");
                return "Balanced";
            }
        }

        public async Task EnableHibernateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync(AppConstants.Process.PowerCfg, "/hibernate on", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"启用休眠失败: {ex.Message}");
            }
        }

        public async Task DisableHibernateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync(AppConstants.Process.PowerCfg, "/hibernate off", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"禁用休眠失败: {ex.Message}");
            }
        }

        public async Task<bool> IsHibernateEnabledAsync(CancellationToken ct = default)
        {
            try
            {
                var output = await RunProcessWithOutputAsync(AppConstants.Process.PowerCfg, "/a", ct).ConfigureAwait(false);

                return output.Contains("休眠已启用", StringComparison.OrdinalIgnoreCase) ||
                       (!output.Contains("Hibernation has not been enabled", StringComparison.OrdinalIgnoreCase) &&
                        output.Contains("The hiberfile size", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"查询休眠状态失败: {ex.Message}");
                return false;
            }
        }
    }
}

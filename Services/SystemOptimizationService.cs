using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface ISystemOptimizationService
    {
        Task CleanTempFilesAsync(CancellationToken ct = default);
        Task ResetHostsFileAsync(CancellationToken ct = default);
        Task SetPowerPlanAsync(string powerPlan, CancellationToken ct = default);
        Task SetPowerPlanByGuidAsync(string guid, CancellationToken ct = default);
        Task<string> GetCurrentPowerPlanAsync(CancellationToken ct = default);
        Task<List<PowerPlanInfo>> GetAvailablePowerPlansAsync(CancellationToken ct = default);
        Task CleanWindowsUpdateCacheAsync(CancellationToken ct = default);
        Task FlushDnsAsync(CancellationToken ct = default);
        Task CleanThumbnailCacheAsync(CancellationToken ct = default);
        Task CleanMemoryAsync(CancellationToken ct = default);
        Task RestartExplorerAsync(CancellationToken ct = default);
        Task SetAutoUpdateAsync(bool enabled, CancellationToken ct = default);
        Task<bool> IsAutoUpdateEnabledAsync(CancellationToken ct = default);
        Task SetHibernateAsync(bool enabled, CancellationToken ct = default);
        Task<bool> IsHibernateEnabledAsync(CancellationToken ct = default);
        Task CleanUpdateResidueAsync(CancellationToken ct = default);
        Task ResetLspAsync(CancellationToken ct = default);
        Task SetUacAsync(bool enabled, CancellationToken ct = default);
        Task<bool> IsUacEnabledAsync(CancellationToken ct = default);
        void ExecuteSelfCleanup();
        event Action? RequestApplicationShutdown;
    }

    [SupportedOSPlatform("windows")]
    public partial class SystemOptimizationService : ISystemOptimizationService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;

        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        public SystemOptimizationService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;
        }

        private void DeleteDirectoryContents(string path, CancellationToken ct = default)
        {
            try
            {
                foreach (var file in Directory.GetFiles(path, "*", SearchOption.TopDirectoryOnly))
                {
                    ct.ThrowIfCancellationRequested();
                    TryDeleteFile(file);
                }

                foreach (var dir in Directory.GetDirectories(path))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        Directory.Delete(dir, true);
                    }
                    catch (Exception ex)
                    {
                        _logService.LogInfo($"删除子目录失败（可能被占用）: {dir} - {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理目录内容失败: {path} - {ex.Message}");
            }
        }

        private void TryDeleteFile(string file)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"删除文件失败（可能被占用）: {file} - {ex.Message}");
            }
        }

        private static Task RunProcessAsync(string fileName, string arguments, bool runAs = false, CancellationToken ct = default)
        {
            return ProcessHelper.RunAsync(fileName, arguments, runAs, ct);
        }

        private static async Task<string> RunProcessWithOutputAsync(string fileName, string arguments, CancellationToken ct = default)
        {
            var (output, _) = await ProcessHelper.RunWithOutputAsync(fileName, arguments, ct);
            return output;
        }

        public event Action? RequestApplicationShutdown;
    }
}

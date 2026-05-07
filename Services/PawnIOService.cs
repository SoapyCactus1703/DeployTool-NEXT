using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IPawnIOService
    {
        bool IsPawnIOInstalled();
        Task<PawnIOInstallResult> InstallPawnIOAsync(CancellationToken ct = default);
        Task<bool> EnsurePawnIOInstalledAsync(CancellationToken ct = default);
    }

    [SupportedOSPlatform("windows")]
    public class PawnIOService : IPawnIOService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;

        public PawnIOService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;
        }

        public bool IsPawnIOInstalled()
        {
            try
            {
                var programFilesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppConstants.Paths.PawnIODir, AppConstants.Paths.PawnIOUtilExe);
                if (File.Exists(programFilesPath))
                {
                    _logService.LogInfo("[PawnIO] Program Files 目录已存在");
                    return true;
                }
                
                var programFilesX86Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), AppConstants.Paths.PawnIODir, AppConstants.Paths.PawnIOUtilExe);
                if (File.Exists(programFilesX86Path))
                {
                    _logService.LogInfo("[PawnIO] Program Files (x86) 目录已存在");
                    return true;
                }
                
                _logService.LogInfo("[PawnIO] 驱动未安装");
                return false;
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"[PawnIO] 检测安装状态失败: {ex.Message}");
                return false;
            }
        }

        public async Task<PawnIOInstallResult> InstallPawnIOAsync(CancellationToken ct = default)
        {
            try
            {
                if (IsPawnIOInstalled())
                {
                    _logService.LogInfo("[PawnIO] 驱动已安装，跳过安装");
                    return PawnIOInstallResult.AlreadyInstalled;
                }
                
                var setupPath = GetLocalSetupPath();
                
                if (!File.Exists(setupPath))
                {
                    _logService.LogWarning($"[PawnIO] 未找到本地安装程序: {setupPath}");
                    return PawnIOInstallResult.SetupNotFound;
                }
                
                _logService.LogInfo($"[PawnIO] 找到本地安装程序: {setupPath}");
                
                var startInfo = new ProcessStartInfo
                {
                    FileName = setupPath,
                    Arguments = _appConfigProvider.PawnIOInstallArgs,
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                
                _logService.LogInfo("[PawnIO] 正在安装...");
                
                using (var process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        ct.Register(() =>
                        {
                            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
                        });
                        await process.WaitForExitAsync(ct).ConfigureAwait(false);
                        _logService.LogInfo($"[PawnIO] 安装程序返回码: {process.ExitCode}");
                    }
                }
                
                _logService.LogInfo("[PawnIO] 等待系统注册驱动...");
                await Task.Delay(_appConfigProvider.PawnIOWaitMs, ct).ConfigureAwait(false);

                for (int i = 0; i < _appConfigProvider.PawnIOMaxRetries; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    if (IsPawnIOInstalled())
                    {
                        _logService.LogInfo("[PawnIO] 驱动安装成功!");
                        return PawnIOInstallResult.Success;
                    }
                    _logService.LogInfo($"[PawnIO] 第 {i + 1} 次检测未通过，等待重试...");
                    await Task.Delay(_appConfigProvider.PawnIOShortWaitMs, ct).ConfigureAwait(false);
                }
                
                _logService.LogWarning("[PawnIO] 驱动安装失败");
                return PawnIOInstallResult.InstallFailed;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _logService.LogError($"[PawnIO] 安装过程出错: {ex.Message}");
                await Task.Delay(_appConfigProvider.PawnIOShortWaitMs, ct).ConfigureAwait(false);
                return IsPawnIOInstalled() ? PawnIOInstallResult.Success : PawnIOInstallResult.InstallFailed;
            }
        }

        public async Task<bool> EnsurePawnIOInstalledAsync(CancellationToken ct = default)
        {
            if (IsPawnIOInstalled())
            {
                _logService.LogInfo("[PawnIO] 驱动已安装");
                return true;
            }
            
            _logService.LogInfo("[PawnIO] 驱动未安装，正在尝试安装...");
            var result = await InstallPawnIOAsync(ct).ConfigureAwait(false);
            return result == PawnIOInstallResult.Success || result == PawnIOInstallResult.AlreadyInstalled;
        }

        private string GetLocalSetupPath()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, AppConstants.Paths.PawnIOInstaller);
        }
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IPawnIOService
    {
        bool IsPawnIOInstalled();
        Task<PawnIOInstallResult> InstallPawnIOAsync();
        Task<bool> EnsurePawnIOInstalledAsync();
    }

    public class PawnIOService : IPawnIOService
    {
        private readonly ILogService _logService;

        public PawnIOService(ILogService logService)
        {
            _logService = logService;
        }

        public bool IsPawnIOInstalled()
        {
            try
            {
                var programFilesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PawnIO", "PawnIOUtil.exe");
                if (File.Exists(programFilesPath))
                {
                    _logService.LogInfo("[PawnIO] Program Files 目录已存在");
                    return true;
                }
                
                var programFilesX86Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "PawnIO", "PawnIOUtil.exe");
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

        public async Task<PawnIOInstallResult> InstallPawnIOAsync()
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
                    Arguments = "-install -silent",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                
                _logService.LogInfo("[PawnIO] 正在安装...");
                
                using (var process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        await process.WaitForExitAsync().ConfigureAwait(false);
                        _logService.LogInfo($"[PawnIO] 安装程序返回码: {process.ExitCode}");
                    }
                }
                
                _logService.LogInfo("[PawnIO] 等待系统注册驱动...");
                await Task.Delay(2000).ConfigureAwait(false);
                
                for (int i = 0; i < 3; i++)
                {
                    if (IsPawnIOInstalled())
                    {
                        _logService.LogInfo("[PawnIO] 驱动安装成功!");
                        return PawnIOInstallResult.Success;
                    }
                    _logService.LogInfo($"[PawnIO] 第 {i + 1} 次检测未通过，等待重试...");
                    await Task.Delay(1000).ConfigureAwait(false);
                }
                
                _logService.LogWarning("[PawnIO] 驱动安装失败");
                return PawnIOInstallResult.InstallFailed;
            }
            catch (Exception ex)
            {
                _logService.LogError($"[PawnIO] 安装过程出错: {ex.Message}");
                await Task.Delay(1000).ConfigureAwait(false);
                return IsPawnIOInstalled() ? PawnIOInstallResult.Success : PawnIOInstallResult.InstallFailed;
            }
        }

        public async Task<bool> EnsurePawnIOInstalledAsync()
        {
            if (IsPawnIOInstalled())
            {
                _logService.LogInfo("[PawnIO] 驱动已安装");
                return true;
            }
            
            _logService.LogInfo("[PawnIO] 驱动未安装，正在尝试安装...");
            var result = await InstallPawnIOAsync().ConfigureAwait(false);
            return result == PawnIOInstallResult.Success || result == PawnIOInstallResult.AlreadyInstalled;
        }

        private string GetLocalSetupPath()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appDir, "Data", "Files", "Drivers", "PawnIO_setup.exe");
        }
    }
}

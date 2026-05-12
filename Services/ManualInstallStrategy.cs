using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class ManualInstallStrategy : IInstallStrategy
    {
        private readonly ILogService _logService;

        public string InstallerType => "manual";
        public bool SupportsRetry => false;

        public ManualInstallStrategy(ILogService logService)
        {
            _logService = logService;
        }

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"等待手动安装: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var filePath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, item.Category, item.File);

            if (!File.Exists(filePath))
            {
                return CreateFailedResult(item, "安装文件不存在");
            }

            var result = new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                Status = InstallStatus.Running
            };

            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                };

                using var process = System.Diagnostics.Process.Start(startInfo);
                if (process == null)
                {
                    result.Status = InstallStatus.Failed;
                    result.Message = "无法启动安装程序";
                    result.EndTime = DateTime.Now;
                    return result;
                }

                _logService.LogInfo($"已启动手动安装: {item.Name}，等待用户完成...");

                await Task.Run(() => process.WaitForExit(), ct).ConfigureAwait(false);

                result.ExitCode = process.ExitCode;
                result.Status = process.ExitCode == 0 ? InstallStatus.Success : InstallStatus.Failed;
                result.Message = process.ExitCode == 0 ? "手动安装完成" : $"安装程序退出码: {process.ExitCode}";
                _logService.LogInfo($"手动安装完成: {item.Name} - {result.Message}");
            }
            catch (OperationCanceledException)
            {
                result.Status = InstallStatus.Failed;
                result.Message = "安装已取消";
            }
            catch (Exception ex)
            {
                result.Status = InstallStatus.Failed;
                result.Message = $"启动安装程序失败: {ex.Message}";
                _logService.LogError($"手动安装失败: {item.Name} - {ex.Message}");
            }

            result.EndTime = DateTime.Now;
            return result;
        }

        private static InstallResult CreateFailedResult(SoftwareInfo item, string message)
        {
            return new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now,
                Status = InstallStatus.Failed,
                Message = message
            };
        }
    }
}

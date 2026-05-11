using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class OpenTxtInstallStrategy : IInstallStrategy
    {
        private readonly ILogService _logService;

        public string InstallerType => AppConstants.Install.InstallerTypeOpenTxt;
        public bool SupportsRetry => false;

        public OpenTxtInstallStrategy(ILogService logService)
        {
            _logService = logService;
        }

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"正在打开: {item.Name}";
        }

        public Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var result = new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                Status = InstallStatus.Running
            };

            try
            {
                var txtPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, item.File);

                if (!File.Exists(txtPath))
                {
                    result.Status = InstallStatus.Failed;
                    result.Message = $"文件不存在：{txtPath}";
                    _logService.LogWarning($"文本文件不存在：{txtPath}");
                    result.EndTime = DateTime.Now;
                    return Task.FromResult(result);
                }

                ProcessHelper.StartShellProcess("notepad.exe", txtPath);

                result.Status = InstallStatus.Success;
                result.Message = "已打开文本文件";
                _logService.LogInfo($"已打开文本文件: {txtPath}");
            }
            catch (Exception ex)
            {
                result.Status = InstallStatus.Failed;
                result.Message = $"打开文件失败: {ex.Message}";
                _logService.LogError($"打开文本文件失败: {ex.Message}");
            }

            result.EndTime = DateTime.Now;
            return Task.FromResult(result);
        }
    }
}

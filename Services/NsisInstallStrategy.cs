using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class NsisInstallStrategy : IInstallStrategy
    {
        private readonly ILogService _logService;

        public string InstallerType => AppConstants.Install.InstallerTypeDefault;
        public bool SupportsRetry => true;

        public NsisInstallStrategy(ILogService logService)
        {
            _logService = logService;
        }

        public string GetStatusMessage(SoftwareInfo item)
        {
            return item.IsArchive ? $"检测到压缩包: {item.Name}" : $"正在安装: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var filePath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, item.Category, item.File);

            if (!File.Exists(filePath))
            {
                return InstallProcessHelper.CreateFailedResult(item, "安装文件不存在");
            }

            if (item.IsArchive)
            {
                return new InstallResult
                {
                    SoftwareName = item.Name,
                    FileName = item.File,
                    StartTime = DateTime.Now,
                    EndTime = DateTime.Now,
                    ArchiveType = item.ArchiveType,
                    Status = InstallStatus.ManualRequired,
                    Message = $"压缩包需手动解压运行 [{item.ArchiveType}]",
                    ExitCode = 0
                };
            }

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = filePath,
                Arguments = item.SilentArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(item.CommandPrefix))
            {
                var prefixParts = item.CommandPrefix.Split(' ', 2);
                startInfo.FileName = prefixParts[0];
                startInfo.Arguments = $"{(prefixParts.Length > 1 ? prefixParts[1] + " " : "")}\"{filePath}\" {item.SilentArgs}";
            }

            return await InstallProcessHelper.ExecuteProcessAsync(item, startInfo, AppConstants.Install.SuccessMessage, "安装", ct).ConfigureAwait(false);
        }
    }
}

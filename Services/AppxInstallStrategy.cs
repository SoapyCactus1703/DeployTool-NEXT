using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class AppxInstallStrategy : IInstallStrategy
    {
        public string InstallerType => AppConstants.Install.InstallerTypeAppx;
        public bool SupportsRetry => true;

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"正在安装Microsoft应用: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var scriptPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, "Install-MsApps.ps1");
            var appPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, item.File);

            if (!File.Exists(scriptPath))
            {
                return InstallProcessHelper.CreateFailedResult(item, "安装脚本不存在");
            }

            if (!Directory.Exists(appPath))
            {
                return InstallProcessHelper.CreateFailedResult(item, $"应用目录不存在: {item.File}");
            }

            var filesPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir);
            var scriptCommand = $"& \"{scriptPath}\" -Apps {item.File} -DataPath \"{filesPath}\" -JsonOutput";
            var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(scriptCommand));

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await InstallProcessHelper.ExecuteProcessAsync(item, startInfo, AppConstants.Install.SuccessMessage, "安装", ct).ConfigureAwait(false);
        }
    }
}

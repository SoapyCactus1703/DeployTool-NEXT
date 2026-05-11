using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class BatchInstallStrategy : IInstallStrategy
    {
        public string InstallerType => AppConstants.Install.InstallerTypeBatch;
        public bool SupportsRetry => false;

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"正在执行: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var scriptPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.ScriptsDir, item.File);

            if (!File.Exists(scriptPath))
            {
                return InstallProcessHelper.CreateFailedResult(item, "脚本文件不存在");
            }

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = AppConstants.Process.CmdExe,
                Arguments = $"/c \"\"{scriptPath}\"\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await InstallProcessHelper.ExecuteProcessAsync(item, startInfo, "执行成功", "执行", ct).ConfigureAwait(false);
        }
    }
}

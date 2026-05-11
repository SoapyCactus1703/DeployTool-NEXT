using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class InfDriverInstallStrategy : IInstallStrategy
    {
        private readonly ILogService _logService;

        public string InstallerType => AppConstants.Install.InstallerTypeInfDriver;
        public bool SupportsRetry => false;

        public InfDriverInstallStrategy(ILogService logService)
        {
            _logService = logService;
        }

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"正在安装驱动: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var driverPath = Path.Combine(dataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, item.File);

            if (!Directory.Exists(driverPath))
            {
                return InstallProcessHelper.CreateFailedResult(item, $"驱动目录不存在: {item.File}");
            }

            var infFile = item.InfFile;
            if (string.IsNullOrEmpty(infFile))
            {
                var infFiles = Directory.GetFiles(driverPath, "*.inf", SearchOption.TopDirectoryOnly);
                if (infFiles.Length == 0)
                {
                    return InstallProcessHelper.CreateFailedResult(item, "未找到INF文件");
                }
                infFile = Path.GetFileName(infFiles[0]);
            }

            var infPath = Path.Combine(driverPath, infFile);
            if (!File.Exists(infPath))
            {
                return InstallProcessHelper.CreateFailedResult(item, $"INF文件不存在: {infFile}");
            }

            _logService.LogInfo($"正在安装驱动: {item.Name}");
            _logService.LogInfo($"INF路径: {infPath}");

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/add-driver \"{infPath}\" /install",
                UseShellExecute = true,
                CreateNoWindow = true,
                Verb = "runas"
            };

            var result = await InstallProcessHelper.ExecuteProcessAsync(item, startInfo, "驱动安装成功", "驱动安装", ct).ConfigureAwait(false);
            _logService.LogInfo($"驱动安装完成，退出码: {result.ExitCode}");
            return result;
        }
    }
}

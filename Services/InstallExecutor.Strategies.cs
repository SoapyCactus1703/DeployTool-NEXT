using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public partial class InstallExecutor
    {
        private string GetStatusMessage(SoftwareInfo item)
        {
            return item.InstallerType switch
            {
                AppConstants.Install.InstallerTypeAppx => $"正在安装Microsoft应用: {item.Name}",
                AppConstants.Install.InstallerTypeBatch => $"正在执行: {item.Name}",
                AppConstants.Install.InstallerTypeMigrateUsers => $"正在迁移用户文件夹: {item.Name}",
                AppConstants.Install.InstallerTypeInfDriver => $"正在安装驱动: {item.Name}",
                _ => item.IsArchive ? $"检测到压缩包: {item.Name}" : $"正在安装: {item.Name}"
            };
        }

        private string? DetectArchiveType(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;

            if (fileName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";
            if (fileName.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";

            var ext = Path.GetExtension(fileName).ToLowerInvariant();

            return ext switch
            {
                ".zip" => "zip",
                ".rar" => "rar",
                ".7z" => "7z",
                ".tar" => "tar",
                ".gz" => "gz",
                _ => null
            };
        }

        private async Task<InstallResult> InstallMsAppAsync(SoftwareInfo app, CancellationToken ct)
        {
            var scriptPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, "Install-MsApps.ps1");
            var appPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, app.File);

            if (!File.Exists(scriptPath))
            {
                return CreateFailedResult(app, "安装脚本不存在");
            }

            if (!Directory.Exists(appPath))
            {
                return CreateFailedResult(app, $"应用目录不存在: {app.File}");
            }

            var filesPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir);
            var scriptCommand = $"& \"{scriptPath}\" -Apps {app.File} -DataPath \"{filesPath}\" -JsonOutput";
            var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(scriptCommand));

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await ExecuteProcessAsync(app, startInfo, "安装成功", "安装", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> InstallSoftwareAsync(SoftwareInfo software, CancellationToken ct)
        {
            var filePath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, software.Category, software.File);

            if (!File.Exists(filePath))
            {
                return CreateFailedResult(software, "安装文件不存在");
            }

            if (software.IsArchive)
            {
                return new InstallResult
                {
                    SoftwareName = software.Name,
                    FileName = software.File,
                    StartTime = DateTime.Now,
                    EndTime = DateTime.Now,
                    ArchiveType = software.ArchiveType,
                    Status = InstallStatus.ManualRequired,
                    Message = $"压缩包需手动解压运行 [{software.ArchiveType}]",
                    ExitCode = 0
                };
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = filePath,
                Arguments = software.SilentArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(software.CommandPrefix))
            {
                var prefixParts = software.CommandPrefix.Split(' ', 2);
                startInfo.FileName = prefixParts[0];
                startInfo.Arguments = $"{(prefixParts.Length > 1 ? prefixParts[1] + " " : "")}\"{filePath}\" {software.SilentArgs}";
            }

            return await ExecuteProcessAsync(software, startInfo, "安装成功", "安装", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> InstallInfDriverAsync(SoftwareInfo driver, CancellationToken ct)
        {
            var driverPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, driver.File);

            if (!Directory.Exists(driverPath))
            {
                return CreateFailedResult(driver, $"驱动目录不存在: {driver.File}");
            }

            var infFile = driver.InfFile;
            if (string.IsNullOrEmpty(infFile))
            {
                var infFiles = Directory.GetFiles(driverPath, "*.inf", SearchOption.TopDirectoryOnly);
                if (infFiles.Length == 0)
                {
                    return CreateFailedResult(driver, "未找到INF文件");
                }
                infFile = Path.GetFileName(infFiles[0]);
            }

            var infPath = Path.Combine(driverPath, infFile);
            if (!File.Exists(infPath))
            {
                return CreateFailedResult(driver, $"INF文件不存在: {infFile}");
            }

            Log($"正在安装驱动: {driver.Name}");
            Log($"INF路径: {infPath}");

            var startInfo = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/add-driver \"{infPath}\" /install",
                UseShellExecute = true,
                CreateNoWindow = true,
                Verb = "runas"
            };

            var result = await ExecuteProcessAsync(driver, startInfo, "驱动安装成功", "驱动安装", ct).ConfigureAwait(false);
            Log($"驱动安装完成，退出码: {result.ExitCode}");
            return result;
        }

        private async Task<InstallResult> ExecuteBatchScriptAsync(SoftwareInfo script, CancellationToken ct)
        {
            var scriptPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.ScriptsDir, script.File);

            if (!File.Exists(scriptPath))
            {
                return CreateFailedResult(script, "脚本文件不存在");
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = AppConstants.Process.CmdExe,
                Arguments = $"/c \"\"{scriptPath}\"\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await ExecuteProcessAsync(script, startInfo, "执行成功", "执行", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> OpenTextFileAsync(SoftwareInfo item, CancellationToken ct)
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
                var txtPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, item.File);

                if (!File.Exists(txtPath))
                {
                    result.Status = InstallStatus.Failed;
                    result.Message = $"文件不存在：{txtPath}";
                    _logService.LogWarning($"文本文件不存在：{txtPath}");
                    return result;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = txtPath,
                    UseShellExecute = true
                })?.Dispose();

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
            return result;
        }

        private async Task<InstallResult> MigrateUsersAsync(SoftwareInfo item, CancellationToken ct)
        {
            var migrator = new FolderMigrator(_logService);
            string dstBase = Path.Combine("D:\\Users", Environment.UserName);

            var migrationResult = await migrator.MigrateAsync(dstBase, ct).ConfigureAwait(false);

            var result = new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now,
                ExitCode = migrationResult.Success ? 0 : 1,
                Status = migrationResult.Success ? InstallStatus.Success : InstallStatus.Failed,
                Message = migrationResult.Success
                    ? $"迁移完成（{migrationResult.Folders.Count(f => f.SymlinkCreated)} 个符号链接）"
                    : migrationResult.ErrorMessage
            };

            return result;
        }
    }
}

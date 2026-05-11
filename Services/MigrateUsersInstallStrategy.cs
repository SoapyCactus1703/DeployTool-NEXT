using System;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class MigrateUsersInstallStrategy : IInstallStrategy
    {
        private readonly ILogService _logService;

        public string InstallerType => AppConstants.Install.InstallerTypeMigrateUsers;
        public bool SupportsRetry => false;

        public MigrateUsersInstallStrategy(ILogService logService)
        {
            _logService = logService;
        }

        public string GetStatusMessage(SoftwareInfo item)
        {
            return $"正在迁移用户文件夹: {item.Name}";
        }

        public async Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct)
        {
            var migrator = new FolderMigrator(_logService);
            string dstBase = System.IO.Path.Combine("D:\\Users", Environment.UserName);

            var migrationResult = await migrator.MigrateAsync(dstBase, ct).ConfigureAwait(false);

            return new InstallResult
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
        }
    }
}

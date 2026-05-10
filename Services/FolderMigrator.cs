using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public class FolderMigrator
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateSymbolicLink(
            string lpSymlinkFileName,
            string lpTargetFileName,
            SymbolicLinkType dwFlags);

        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetKnownFolderPath(
            ref Guid id, uint flags, IntPtr token, out IntPtr path);

        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHSetKnownFolderPath(
            ref Guid id, uint flags, IntPtr token, string path);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(
            int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private enum SymbolicLinkType { File = 0, Directory = 1 }

        private const uint KF_FLAG_DONT_VERIFY = 0x00004000;
        private const int SHCNE_UPDATEDIR = 0x8000000;
        private const uint SHCNF_FLUSH = 0x1000;

        private static readonly Guid FOLDERID_Desktop = new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641");
        private static readonly Guid FOLDERID_Documents = new("FDD39AD0-238F-46AF-ADB4-6C85480369C7");
        private static readonly Guid FOLDERID_Downloads = new("374DE290-123F-4565-9164-39C4925E467B");
        private static readonly Guid FOLDERID_Pictures = new("33E28130-4E1E-4676-835A-98395C3BC3BB");
        private static readonly Guid FOLDERID_Videos = new("18989B1D-99B5-455B-841C-AB7C74E4DDFC");
        private static readonly Guid FOLDERID_Music = new("4BD8D571-6D19-48D3-BE97-422220080E43");

        private readonly record struct FolderMapping(
            Guid KnownFolderId, string Name,
            string ResourceId, string IconId);

        private static readonly FolderMapping[] Mappings =
        [
            new(FOLDERID_Desktop,   "Desktop",   "-21769", "-183"),
            new(FOLDERID_Documents, "Documents", "-21770", "-112"),
            new(FOLDERID_Downloads, "Downloads", "-21798", "-184"),
            new(FOLDERID_Pictures,  "Pictures",  "-21779", "-113"),
            new(FOLDERID_Videos,    "Videos",    "-21791", "-189"),
            new(FOLDERID_Music,     "Music",     "-21790", "-108"),
        ];

        private readonly ILogService _logService;

        public FolderMigrator(ILogService logService)
        {
            _logService = logService;
        }

        public async Task<MigrationResult> MigrateAsync(string dstBase, CancellationToken ct = default)
        {
            var result = new MigrationResult();

            if (!Directory.Exists(Path.GetPathRoot(dstBase)))
            {
                result.ErrorMessage = "目标盘不存在";
                return result;
            }

            bool ntfsAvailable = true;
            try
            {
                var driveInfo = new DriveInfo(Path.GetPathRoot(dstBase)!);
                if (!string.Equals(driveInfo.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase))
                {
                    _logService.LogWarning("目标盘非NTFS格式，符号链接不可用，将使用纯注册表方案");
                    ntfsAvailable = false;
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"检测NTFS格式失败: {ex.Message}");
                ntfsAvailable = false;
            }

            foreach (var mapping in Mappings)
            {
                ct.ThrowIfCancellationRequested();

                var folderResult = await MigrateFolderAsync(mapping, dstBase, ntfsAvailable, ct);
                result.Folders.Add(folderResult);
            }

            if (result.Folders.Count > 0 && result.Folders.TrueForAll(f => !f.Success))
            {
                result.ErrorMessage = "所有文件夹迁移均失败";
                return result;
            }

            SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_FLUSH, IntPtr.Zero, IntPtr.Zero);

            result.Success = result.Folders.Exists(f => f.Success);
            return result;
        }

        private async Task<FolderMigrationResult> MigrateFolderAsync(
            FolderMapping mapping, string dstBase, bool useSymlink, CancellationToken ct)
        {
            var result = new FolderMigrationResult { Name = mapping.Name };

            try
            {
                string currentPath = GetKnownFolderPath(mapping.KnownFolderId);
                if (string.IsNullOrEmpty(currentPath))
                {
                    result.ErrorMessage = "无法获取当前路径";
                    return result;
                }

                string targetPath = Path.Combine(dstBase, mapping.Name);
                result.CurrentPath = currentPath;
                result.TargetPath = targetPath;

                _logService.LogInfo($"[{mapping.Name}] {currentPath} → {targetPath}");

                if (!Directory.Exists(targetPath))
                    Directory.CreateDirectory(targetPath);

                await Task.Run(() => CopyDirectory(currentPath, targetPath), ct);

                SetDesktopIni(targetPath, mapping.ResourceId, mapping.IconId);

                try
                {
                    var dir = new DirectoryInfo(targetPath);
                    dir.Attributes |= FileAttributes.ReadOnly;
                }
                catch (Exception ex)
                {
                    _logService.LogWarning($"设置目录属性失败: {ex.Message}");
                }

                var folderId = mapping.KnownFolderId;
                int hr = SHSetKnownFolderPath(ref folderId, 0, IntPtr.Zero, targetPath);
                if (hr != 0)
                {
                    _logService.LogWarning($"[{mapping.Name}] SHSetKnownFolderPath 失败，hr=0x{hr:X8}");
                    result.ErrorMessage = $"设置系统路径失败 (0x{hr:X8})";
                    return result;
                }

                _logService.LogInfo($"[{mapping.Name}] 系统路径已更新至 {targetPath}");

                if (useSymlink && !Directory.Exists(currentPath))
                {
                    bool symlinkCreated = TryCreateSymlink(currentPath, targetPath);
                    result.SymlinkCreated = symlinkCreated;
                }

                result.Success = true;
                _logService.LogInfo($"[{mapping.Name}] 迁移完成" +
                    (result.SymlinkCreated ? "（含符号链接）" : ""));
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logService.LogError($"[{mapping.Name}] 迁移失败: {ex.Message}");
            }

            return result;
        }

        private bool TryCreateSymlink(string currentPath, string targetPath)
        {
            try
            {
                bool created = CreateSymbolicLink(currentPath, targetPath, SymbolicLinkType.Directory);
                if (!created)
                {
                    int error = Marshal.GetLastWin32Error();
                    _logService.LogWarning($"符号链接创建失败，错误码: {error}");
                    return false;
                }

                _logService.LogInfo($"符号链接已创建: {currentPath} → {targetPath}");
                return true;
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"符号链接创建异常: {ex.Message}");
                return false;
            }
        }

        private static string GetKnownFolderPath(Guid knownFolderId)
        {
            if (SHGetKnownFolderPath(ref knownFolderId, 0, IntPtr.Zero, out IntPtr pathPtr) != 0)
                return string.Empty;

            string path = Marshal.PtrToStringUni(pathPtr) ?? string.Empty;
            Marshal.FreeCoTaskMem(pathPtr);
            return path;
        }

        private void CopyDirectory(string sourceDir, string targetDir)
        {
            var source = new DirectoryInfo(sourceDir);

            foreach (var file in source.GetFiles())
            {
                if (file.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    file.CopyTo(Path.Combine(targetDir, file.Name), true);
                }
                catch (IOException ex) { _logService.LogWarning($"复制文件失败: {file.Name} - {ex.Message}"); }
                catch (UnauthorizedAccessException ex) { _logService.LogWarning($"复制文件无权限: {file.Name} - {ex.Message}"); }
            }

            foreach (var subdir in source.GetDirectories())
            {
                if ((subdir.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;

                string targetSub = Path.Combine(targetDir, subdir.Name);
                Directory.CreateDirectory(targetSub);
                CopyDirectory(subdir.FullName, targetSub);
            }
        }

        private static void SetDesktopIni(string folderPath, string resourceId, string iconId)
        {
            try
            {
                string iniPath = Path.Combine(folderPath, "desktop.ini");

                if (File.Exists(iniPath))
                {
                    var fi = new FileInfo(iniPath);
                    fi.Attributes = FileAttributes.Normal;
                }

                string content =
                    "[.ShellClassInfo]\r\n" +
                    $"LocalizedResourceName=@%SystemRoot%\\system32\\shell32.dll,{resourceId}\r\n" +
                    $"IconResource=%SystemRoot%\\system32\\imageres.dll,{iconId}";

                File.WriteAllText(iniPath, content, System.Text.Encoding.Unicode);

                var iniFi = new FileInfo(iniPath);
                iniFi.Attributes = FileAttributes.Hidden | FileAttributes.System;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置desktop.ini属性失败: {ex.Message}");
            }
        }
    }

    public class MigrationResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public List<FolderMigrationResult> Folders { get; set; } = [];
    }

    public class FolderMigrationResult
    {
        public string Name { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string CurrentPath { get; set; } = string.Empty;
        public string TargetPath { get; set; } = string.Empty;
        public bool SymlinkCreated { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }
}

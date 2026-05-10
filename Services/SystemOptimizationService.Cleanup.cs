using System;
using System.IO;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class SystemOptimizationService
    {
        public async Task CleanTempFilesAsync(CancellationToken ct = default)
        {
            await Task.Run(() =>
            {
                try
                {
                    var tempPath = Path.GetTempPath();
                    if (Directory.Exists(tempPath))
                    {
                        DeleteDirectoryContents(tempPath, ct);
                    }

                    ct.ThrowIfCancellationRequested();

                    var windowsTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
                    if (Directory.Exists(windowsTemp))
                    {
                        DeleteDirectoryContents(windowsTemp, ct);
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _logService.LogWarning($"清理临时文件失败: {ex.Message}");
                }
            }, ct).ConfigureAwait(false);
        }

        public async Task ResetHostsFileAsync(CancellationToken ct = default)
        {
            try
            {
                var hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "drivers", "etc", "hosts");
                var defaultHostsContent = @"# Copyright (c) 1993-2009 Microsoft Corp.
#
# This is a sample HOSTS file used by Microsoft TCP/IP for Windows.
#
# This file contains the mappings of IP addresses to host names. Each
# entry should be kept on an individual line. The IP address should be
# placed in the first column followed by the corresponding host name.
# The IP address and the host name should be separated by at least one
# space.
#
# Additionally, comments (such as these) may be inserted on individual
# lines or following the machine name denoted by a '#' symbol.
#
# For example:
#
#      102.54.94.97     rhino.acme.com          # source server
#       38.25.63.10     x.acme.com              # x client host

# localhost name resolution is handled within DNS itself.
#	127.0.0.1       localhost
#	::1             localhost
";
                await Task.Run(() => File.WriteAllText(hostsPath, defaultHostsContent, Encoding.UTF8), ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"重置HOSTS文件失败: {ex.Message}");
            }
        }

        public async Task CleanWindowsUpdateCacheAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync(AppConstants.Process.CmdExe, AppConstants.Process.ArgsStopUpdateServices, runAs: true, ct: ct).ConfigureAwait(false);
                await Task.Delay(1000, ct).ConfigureAwait(false);

                var softwareDistribution = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download");
                if (Directory.Exists(softwareDistribution))
                {
                    await Task.Run(() => DeleteDirectoryContents(softwareDistribution, ct), ct).ConfigureAwait(false);
                }

                await RunProcessAsync(AppConstants.Process.CmdExe, AppConstants.Process.ArgsStartUpdateServices, runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理Windows更新缓存失败: {ex.Message}");
            }
        }

        public async Task CleanThumbnailCacheAsync(CancellationToken ct = default)
        {
            try
            {
                var thumbCachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Explorer");
                if (Directory.Exists(thumbCachePath))
                {
                    await Task.Run(() =>
                    {
                        foreach (var file in Directory.GetFiles(thumbCachePath, "thumbcache_*.db"))
                        {
                            ct.ThrowIfCancellationRequested();
                            TryDeleteFile(file);
                        }
                    }, ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理缩略图缓存失败: {ex.Message}");
            }
        }

        public async Task CleanMemoryAsync(CancellationToken ct = default)
        {
            try
            {
                await Task.Run(() =>
                {
                    using var currentProcess = System.Diagnostics.Process.GetCurrentProcess();
                    try
                    {
                        EmptyWorkingSet(currentProcess.Handle);
                    }
                    catch (Exception ex)
                    {
                        _logService.LogInfo($"清理当前进程内存失败: {ex.Message}");
                    }
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"内存清理失败: {ex.Message}");
            }
        }

        public async Task CleanUpdateResidueAsync(CancellationToken ct = default)
        {
            try
            {
                var paths = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "WinSxS", "Backup"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")
                };

                await RunProcessAsync(AppConstants.Process.CmdExe, AppConstants.Process.ArgsStopUpdateServices, runAs: true, ct: ct).ConfigureAwait(false);
                await Task.Delay(1000, ct).ConfigureAwait(false);

                foreach (var path in paths)
                {
                    ct.ThrowIfCancellationRequested();
                    if (Directory.Exists(path))
                    {
                        try
                        {
                            await Task.Run(() => DeleteDirectoryContents(path, ct), ct).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _logService.LogInfo($"清理更新残留失败: {path} - {ex.Message}");
                        }
                    }
                }

                await RunProcessAsync(AppConstants.Process.CmdExe, AppConstants.Process.ArgsStartUpdateServices, runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理更新残留失败: {ex.Message}");
            }
        }
    }
}

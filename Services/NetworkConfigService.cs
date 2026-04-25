using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface INetworkConfigService
    {
        bool IsServerAvailable { get; }
        string ServerAddress { get; }
        string LocalCachePath { get; }
        string NetworkFilesPath { get; }
        string NetworkConfigPath { get; }
        string NetworkPlansPath { get; }
        string NetworkDriversPath { get; }
        Task<bool> CheckServerConnectionAsync();
        Task<bool> SyncConfigFromServerAsync();
        Task<VersionInfo?> GetServerVersionAsync();
        VersionInfo? GetLocalVersion();
        string GetServerFilePath(string category, string file);
        string GetLocalCacheFilePath(string category, string file);
        bool IsFileCached(string category, string file);
        bool IsDirectoryCached(string category, string directory);
        event EventHandler<string>? StatusChanged;
    }

    public class NetworkConfigService : INetworkConfigService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private readonly string _serverIp;
        private readonly string _shareName;
        private readonly string _localCachePath;
        private volatile bool _isServerAvailable;

        public bool IsServerAvailable => _isServerAvailable;
        public string ServerAddress => $"\\\\{_serverIp}\\{_shareName}";
        public string LocalCachePath => _localCachePath;
        public string NetworkFilesPath => _appConfigProvider.NetworkFilesPath;
        public string NetworkConfigPath => _appConfigProvider.NetworkConfigPath;
        public string NetworkPlansPath => _appConfigProvider.NetworkPlansPath;
        public string NetworkDriversPath => _appConfigProvider.NetworkDriversPath;

        public event EventHandler<string>? StatusChanged;

        public NetworkConfigService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;

            _serverIp = _appConfigProvider.ServerIp;
            _shareName = _appConfigProvider.ShareName;
            _localCachePath = _appConfigProvider.LocalCachePath;
            _isServerAvailable = false;
        }

        public async Task<bool> CheckServerConnectionAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var driversPath = $"\\\\{_serverIp}\\{_shareName}\\SDIO_Server\\drivers";

                    if (Directory.Exists(driversPath))
                    {
                        _isServerAvailable = true;
                        _logService.LogInfo($"驱动库连接成功：{driversPath}");
                        StatusChanged?.Invoke(this, "驱动库连接成功");
                        return true;
                    }

                    _isServerAvailable = false;
                    _logService.LogWarning($"驱动库路径不存在：{driversPath}");
                    StatusChanged?.Invoke(this, "驱动库路径不存在");
                    return false;
                }
                catch (Exception ex)
                {
                    _isServerAvailable = false;
                    _logService.LogError($"服务器连接失败: {ex.Message}");
                    StatusChanged?.Invoke(this, $"服务器连接失败: {ex.Message}");
                    return false;
                }
            }).ConfigureAwait(false);
        }

        public async Task<bool> SyncConfigFromServerAsync()
        {
            if (!_isServerAvailable)
            {
                var connected = await CheckServerConnectionAsync().ConfigureAwait(false);
                if (!connected)
                {
                    _logService.LogWarning("无法同步配置: 服务器不可用");
                    return false;
                }
            }

            try
            {
                StatusChanged?.Invoke(this, "正在同步配置文件...");
                _logService.LogInfo("开始同步配置文件");

                var serverConfigPath = $"\\\\{_serverIp}\\{_shareName}\\Config";
                var localConfigPath = Path.Combine(_localCachePath, "Config");

                if (!Directory.Exists(localConfigPath))
                {
                    Directory.CreateDirectory(localConfigPath);
                }

                var configFiles = new[] { "软件库.json", "单项功能.json", "安装状态接口.json", "自定义部署.json" };
                var syncSuccess = false;

                foreach (var file in configFiles)
                {
                    var srcFile = Path.Combine(serverConfigPath, file);
                    var dstFile = Path.Combine(localConfigPath, file);

                    if (File.Exists(srcFile))
                    {
                        try
                        {
                            var tempFile = dstFile + ".tmp";
                            File.Copy(srcFile, tempFile, true);
                            File.Move(tempFile, dstFile, overwrite: true);
                            _logService.LogInfo($"已同步配置: {file}");
                            syncSuccess = true;
                        }
                        catch (Exception ex)
                        {
                            _logService.LogWarning($"同步配置失败 {file}: {ex.Message}");
                        }
                    }
                }

                var serverPlansPath = $"\\\\{_serverIp}\\{_shareName}\\Plans";
                var localPlansPath = Path.Combine(_localCachePath, "Plans");

                if (!Directory.Exists(localPlansPath))
                {
                    Directory.CreateDirectory(localPlansPath);
                }

                if (Directory.Exists(serverPlansPath))
                {
                    foreach (var categoryDir in Directory.GetDirectories(serverPlansPath))
                    {
                        var categoryName = Path.GetFileName(categoryDir);
                        var localCategoryPath = Path.Combine(localPlansPath, categoryName);

                        if (!Directory.Exists(localCategoryPath))
                        {
                            Directory.CreateDirectory(localCategoryPath);
                        }

                        foreach (var planFile in Directory.GetFiles(categoryDir, "*.json"))
                        {
                            var fileName = Path.GetFileName(planFile);
                            var dstFile = Path.Combine(localCategoryPath, fileName);
                            try
                            {
                                var tempFile = dstFile + ".tmp";
                                File.Copy(planFile, tempFile, true);
                                File.Move(tempFile, dstFile, overwrite: true);
                                _logService.LogInfo($"已同步方案: {categoryName}/{fileName}");
                                syncSuccess = true;
                            }
                            catch (Exception ex)
                            {
                                _logService.LogWarning($"同步方案失败 {categoryName}/{fileName}: {ex.Message}");
                            }
                        }
                    }
                }

                var serverVersionPath = $"\\\\{_serverIp}\\{_shareName}\\Config\\version.json";
                var localVersionPath = Path.Combine(_localCachePath, "version.json");
                if (File.Exists(serverVersionPath))
                {
                    try
                    {
                        var tempFile = localVersionPath + ".tmp";
                        File.Copy(serverVersionPath, tempFile, true);
                        File.Move(tempFile, localVersionPath, overwrite: true);
                    }
                    catch (Exception ex)
                    {
                        _logService.LogWarning($"同步版本文件失败: {ex.Message}");
                    }
                }

                if (syncSuccess)
                {
                    StatusChanged?.Invoke(this, "配置同步完成");
                    _logService.LogInfo("配置文件同步完成");
                    return true;
                }
                else
                {
                    StatusChanged?.Invoke(this, "使用缓存配置");
                    _logService.LogWarning("配置同步失败，使用缓存");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logService.LogError($"同步配置失败: {ex.Message}");
                StatusChanged?.Invoke(this, $"同步失败: {ex.Message}");
                return false;
            }
        }

        public async Task<VersionInfo?> GetServerVersionAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var versionPath = $"\\\\{_serverIp}\\{_shareName}\\Config\\version.json";

                    if (!File.Exists(versionPath))
                    {
                        return null;
                    }

                    var json = JsonOptionsProvider.ReadJsonFile(versionPath);
                    return JsonSerializer.Deserialize<VersionInfo>(json);
                }
                catch (Exception ex)
                {
                    _logService.LogError($"读取服务器版本失败: {ex.Message}");
                    return null;
                }
            }).ConfigureAwait(false);
        }

        public VersionInfo? GetLocalVersion()
        {
            try
            {
                var versionPath = Path.Combine(_localCachePath, "version.json");

                if (!File.Exists(versionPath))
                {
                    return null;
                }

                var json = JsonOptionsProvider.ReadJsonFile(versionPath);
                return JsonSerializer.Deserialize<VersionInfo>(json);
            }
            catch (Exception ex)
            {
                _logService.LogError($"读取本地版本失败: {ex.Message}");
                return null;
            }
        }

        public string GetServerFilePath(string category, string file)
        {
            return $"\\\\{_serverIp}\\{_shareName}\\Files\\{category}\\{file}";
        }

        public string GetLocalCacheFilePath(string category, string file)
        {
            return Path.Combine(_localCachePath, "Files", category, file);
        }

        public bool IsFileCached(string category, string file)
        {
            var localPath = GetLocalCacheFilePath(category, file);
            return File.Exists(localPath);
        }

        public bool IsDirectoryCached(string category, string directory)
        {
            var localPath = Path.Combine(_localCachePath, "Files", category, directory);
            return Directory.Exists(localPath);
        }
    }
}

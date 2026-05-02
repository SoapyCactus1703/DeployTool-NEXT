using System.IO;
using System.Text.Json;
using System.Threading;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IAppConfigProvider
    {
        AppConfiguration Configuration { get; }
        string ServerIp { get; }
        string ShareName { get; }
        string LocalCachePath { get; }
        byte[] GetEncryptedActivationKeyBytes();
        bool IsWpsActivationEncrypted { get; }
        string GiteeRepo { get; }
        string ServerBasePath { get; }
        string NetworkFilesPath { get; }
        string NetworkConfigPath { get; }
        string NetworkPlansPath { get; }
        string NetworkDriversPath { get; }
        List<string> PawnIOUninstallPaths { get; }
        List<string> SdioExecutables { get; }
        string Driver360Filename { get; }
        void Reload();
    }

    public class AppConfigProvider : IAppConfigProvider
    {
        private volatile AppConfiguration _configuration;
        private readonly string _configFilePath;
        private readonly object _reloadLock = new();

        public AppConfiguration Configuration => _configuration;
        public string ServerIp => _configuration.Network.ServerIp;
        public string ShareName => _configuration.Network.ShareName;
        public string LocalCachePath => _configuration.Network.LocalCachePath;
        public byte[] GetEncryptedActivationKeyBytes()
        {
            var key = _configuration.WpsActivation?.ActivationKey ?? string.Empty;
            return string.IsNullOrEmpty(key) ? Array.Empty<byte>() : System.Text.Encoding.UTF8.GetBytes(key);
        }
        public bool IsWpsActivationEncrypted => _configuration.WpsActivation?.Encrypted ?? false;
        public string GiteeRepo => _configuration.Update?.GiteeRepo ?? AppConstants.Update.DefaultGiteeRepo;

        public string ServerBasePath => $"\\\\{ServerIp}\\{ShareName}";
        public string NetworkFilesPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.FilesDir}";
        public string NetworkConfigPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.ConfigDir}";
        public string NetworkPlansPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.PlansDir}";
        public string NetworkDriversPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.DriversDir}";
        public List<string> PawnIOUninstallPaths => _configuration.PawnIO.UninstallPaths;
        public List<string> SdioExecutables => _configuration.Drivers.SdioExecutables;
        public string Driver360Filename => _configuration.Drivers.Driver360Filename;

        public AppConfigProvider()
        {
            _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.Paths.DataDir, AppConstants.Paths.ConfigDir, AppConstants.Paths.AppSettingsFile);
            _configuration = LoadConfiguration();
        }

        public void Reload()
        {
            lock (_reloadLock)
            {
                _configuration = LoadConfiguration();
            }
        }

        private AppConfiguration LoadConfiguration()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[Config] 尝试加载配置文件：{_configFilePath}");
                System.Diagnostics.Debug.WriteLine($"[Config] 文件存在：{File.Exists(_configFilePath)}");
                
                if (File.Exists(_configFilePath))
                {
                    var json = JsonOptionsProvider.ReadJsonFile(_configFilePath);
                    System.Diagnostics.Debug.WriteLine($"[Config] JSON 内容：{json}");
                    
                    var config = JsonSerializer.Deserialize<AppConfiguration>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    if (config != null) 
                    {
                        System.Diagnostics.Debug.WriteLine($"[Config] 加载成功，WPS 激活码：{(string.IsNullOrEmpty(config.WpsActivation?.ActivationKey) ? "未配置" : "***")}");
                        return config;
                    }
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Config] 加载应用配置失败：{ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[Config] 堆栈跟踪：{ex.StackTrace}");
            }

            return new AppConfiguration();
        }
    }
}

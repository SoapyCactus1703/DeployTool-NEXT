using System.IO;
using System.Text.Json;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IAppConfigProvider
    {
        AppConfiguration Configuration { get; }
        string ServerIp { get; }
        string ShareName { get; }
        string LocalCachePath { get; }
        string WpsActivationKey { get; }
        string GiteeRepo { get; }
        string ServerBasePath { get; }
        string NetworkFilesPath { get; }
        string NetworkConfigPath { get; }
        string NetworkPlansPath { get; }
        string NetworkDriversPath { get; }
        void Reload();
    }

    public class AppConfigProvider : IAppConfigProvider
    {
        private AppConfiguration _configuration;
        private readonly string _configFilePath;

        public AppConfiguration Configuration => _configuration;
        public string ServerIp => _configuration.Network.ServerIp;
        public string ShareName => _configuration.Network.ShareName;
        public string LocalCachePath => _configuration.Network.LocalCachePath;
        public string WpsActivationKey => _configuration.WpsActivation.ActivationKey;
        public string GiteeRepo => _configuration.Update?.GiteeRepo ?? "soapycactus1703SoapyCactus1703/DeployTool";

        public string ServerBasePath => $"\\\\{ServerIp}\\{ShareName}";
        public string NetworkFilesPath => $"\\\\{ServerIp}\\{ShareName}\\Files";
        public string NetworkConfigPath => $"\\\\{ServerIp}\\{ShareName}\\Config";
        public string NetworkPlansPath => $"\\\\{ServerIp}\\{ShareName}\\Plans";
        public string NetworkDriversPath => $"\\\\{ServerIp}\\{ShareName}\\Drivers";

        public AppConfigProvider()
        {
            _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Config", "appsettings.json");
            _configuration = LoadConfiguration();
        }

        public void Reload()
        {
            _configuration = LoadConfiguration();
        }

        private AppConfiguration LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    var json = JsonOptionsProvider.ReadJsonFile(_configFilePath);
                    var config = JsonSerializer.Deserialize<AppConfiguration>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    if (config != null) return config;
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Config] 加载应用配置失败: {ex.Message}");
            }

            return new AppConfiguration();
        }
    }
}

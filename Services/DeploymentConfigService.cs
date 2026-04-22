using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IDeploymentConfigService
    {
        List<DeploymentCategory> GetDeploymentCategories();
        DeploymentPlan? LoadPlan(string category, string name);
        List<SingleItemConfig> GetSingleItems();
        SingleItemConfig? LoadSingleItem(string id);
        CustomDeploymentConfig? GetCustomDeploymentConfig();
        bool HasCustomDeploymentConfig { get; }
        bool CheckSystemRequirement(string planType, out string message);
        bool IsWindows10OrLater();
        SoftwareConfig? GetSoftwareConfig(string category, string file);
        Task InitializeAsync();
        Task ReloadConfigsAsync();
        bool UseNetworkMode { get; }
        bool IsServerConnected { get; }
        string GetDataPath();
    }

    public class DeploymentConfigService : IDeploymentConfigService
    {
        private readonly string _localDataPath;
        private readonly ILogService _logService;
        private readonly INetworkConfigService? _networkService;
        private readonly object _lock = new();
        private Dictionary<string, SoftwareConfig> _softwareLib = new();
        private List<DeploymentCategory>? _cachedCategories;
        private List<SingleItemConfig>? _cachedSingleItems;
        private bool _useNetworkMode;
        private bool _isServerConnected;
        private bool _isInitialized;

        public bool UseNetworkMode => _useNetworkMode;
        public bool IsServerConnected => _isServerConnected;

        public DeploymentConfigService(ILogService logService, INetworkConfigService? networkService = null)
        {
            _logService = logService;
            _networkService = networkService;
            _localDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            _isInitialized = false;
            _isServerConnected = false;
            _useNetworkMode = false;

            LoadConfigs();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            if (_networkService != null)
            {
                try
                {
                    _isServerConnected = await _networkService.CheckServerConnectionAsync();

                    if (_isServerConnected)
                    {
                        _useNetworkMode = true;
                        _logService.LogInfo("使用网络模式加载配置");
                        LoadConfigs();
                    }
                    else
                    {
                        _logService.LogWarning("服务器不可用，使用本地模式");
                    }
                }
                catch (Exception ex)
                {
                    _logService.LogError($"网络初始化失败: {ex.Message}");
                    _isServerConnected = false;
                }
            }

            _isInitialized = true;
        }

        private string GetConfigPath()
        {
            if (_useNetworkMode && _networkService != null)
            {
                return _networkService.NetworkConfigPath;
            }
            return Path.Combine(_localDataPath, "Config");
        }

        private string GetPlansPath()
        {
            if (_useNetworkMode && _networkService != null)
            {
                return _networkService.NetworkPlansPath;
            }
            return Path.Combine(_localDataPath, "Plans");
        }

        public async Task ReloadConfigsAsync()
        {
            if (_networkService != null)
            {
                try
                {
                    _isServerConnected = await _networkService.CheckServerConnectionAsync();
                    _useNetworkMode = _isServerConnected;
                }
                catch (Exception ex)
                {
                    _logService.LogWarning($"重连服务器失败: {ex.Message}");
                    _isServerConnected = false;
                    _useNetworkMode = false;
                }
            }
            LoadConfigs();
        }

        private void LoadConfigs()
        {
            lock (_lock)
            {
                _cachedCategories = null;
                _cachedSingleItems = null;

                try
                {
                    var configPath = GetConfigPath();
                    var softwareLibPath = Path.Combine(configPath, "软件库.json");
                    if (File.Exists(softwareLibPath))
                    {
                        var json = JsonOptionsProvider.ReadJsonFile(softwareLibPath);
                        var doc = JsonDocument.Parse(json);
                        _softwareLib.Clear();

                        if (doc.RootElement.TryGetProperty("software", out var software))
                        {
                            foreach (var category in software.EnumerateObject())
                            {
                                foreach (var sw in category.Value.EnumerateObject())
                                {
                                    var key = $"{category.Name}/{sw.Name}";
                                    var config = JsonSerializer.Deserialize<SoftwareConfig>(sw.Value.GetRawText());
                                    if (config != null)
                                    {
                                        _softwareLib[key] = config;
                                    }
                                }
                            }
                        }
                        _logService.LogInfo($"已加载软件库配置，共 {_softwareLib.Count} 项");
                    }
                    else
                    {
                        _logService.LogWarning($"软件库配置文件不存在: {softwareLibPath}");
                    }
                }
                catch (Exception ex)
                {
                    _logService.LogError($"加载配置失败: {ex.Message}");
                }
            }
        }

        public List<DeploymentCategory> GetDeploymentCategories()
        {
            lock (_lock)
            {
                if (_cachedCategories != null) return _cachedCategories;

            var categories = new List<DeploymentCategory>();
            var plansPath = GetPlansPath();

            if (!Directory.Exists(plansPath))
            {
                _logService.LogWarning($"部署方案目录不存在: {plansPath}");
                return categories;
            }

            foreach (var categoryDir in Directory.GetDirectories(plansPath))
            {
                var categoryName = Path.GetFileName(categoryDir);
                var category = new DeploymentCategory
                {
                    Name = categoryName,
                    DisplayName = categoryName,
                    Plans = new List<DeploymentPlanInfo>()
                };

                foreach (var planFile in Directory.GetFiles(categoryDir, "*.json"))
                {
                    try
                    {
                        var json = JsonOptionsProvider.ReadJsonFile(planFile);
                        var planInfo = JsonSerializer.Deserialize<DeploymentPlanInfo>(json);
                        if (planInfo != null)
                        {
                            planInfo.FileName = Path.GetFileNameWithoutExtension(planFile);
                            planInfo.Category = categoryName;
                            category.Plans.Add(planInfo);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logService.LogError($"读取方案失败 {planFile}: {ex.Message}");
                    }
                }

                if (category.Plans.Any())
                {
                    categories.Add(category);
                }
            }

            return _cachedCategories = categories;
            }
        }

        public DeploymentPlan? LoadPlan(string category, string name)
        {
            var planPath = Path.Combine(GetPlansPath(), category, $"{name}.json");

            if (!File.Exists(planPath))
            {
                _logService.LogError($"部署方案不存在: {planPath}");
                return null;
            }

            try
            {
                var json = JsonOptionsProvider.ReadJsonFile(planPath);
                return JsonSerializer.Deserialize<DeploymentPlan>(json, JsonOptionsProvider.SnakeCase);
            }
            catch (Exception ex)
            {
                _logService.LogError($"解析部署方案失败: {ex.Message}");
                return null;
            }
        }

        public List<SingleItemConfig> GetSingleItems()
        {
            lock (_lock)
            {
                if (_cachedSingleItems != null) return _cachedSingleItems;

            var items = new List<SingleItemConfig>();
            var singleItemsPath = Path.Combine(GetConfigPath(), "单项功能.json");

            if (!File.Exists(singleItemsPath))
            {
                _logService.LogWarning("单项功能配置文件不存在");
                return _cachedSingleItems = items;
            }

            try
            {
                var json = JsonOptionsProvider.ReadJsonFile(singleItemsPath);
                var config = JsonSerializer.Deserialize<SingleItemsConfig>(json, JsonOptionsProvider.SnakeCase);
                if (config?.SingleItemsList != null)
                {
                    items.AddRange(config.SingleItemsList);
                }
            }
            catch (Exception ex)
            {
                _logService.LogError($"加载单项功能配置失败: {ex.Message}");
            }

            return _cachedSingleItems = items;
            }
        }

        public SingleItemConfig? LoadSingleItem(string id)
        {
            var items = GetSingleItems();
            return items.FirstOrDefault(i => i.Id == id);
        }

        public bool CheckSystemRequirement(string planType, out string message)
        {
            message = string.Empty;
            var isWin10OrLater = IsWindows10OrLater();

            if (planType == "旧电脑")
            {
                if (isWin10OrLater)
                {
                    message = "提示：当前系统为Windows 10或更高版本，建议使用\"新电脑\"部署方案。";
                    _logService.LogWarning(message);
                }
                return true;
            }
            else if (planType == "新电脑")
            {
                if (!isWin10OrLater)
                {
                    message = "错误：新电脑部署方案仅支持Windows 10/11系统。当前系统版本过低，请使用\"旧电脑\"部署方案。";
                    _logService.LogError(message);
                    return false;
                }
            }

            return true;
        }

        public bool IsWindows10OrLater()
        {
            try
            {
                var versionText = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                    "CurrentMajorVersionNumber", null) as int?;
                if (versionText.HasValue)
                    return versionText.Value >= 10;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Config] Windows版本检测失败: {ex.Message}");
            }

            var version = Environment.OSVersion.Version;
            return version.Major >= 10;
        }

        public SoftwareConfig? GetSoftwareConfig(string category, string file)
        {
            var key = $"{category}/{file}";
            return _softwareLib?.GetValueOrDefault(key);
        }

        public string GetDataPath()
        {
            if (_useNetworkMode && _networkService != null)
            {
                return _networkService.NetworkFilesPath;
            }
            return _localDataPath;
        }

        private bool _hasCustomDeploymentConfig;
        private bool _hasCustomDeploymentConfigChecked;

        public bool HasCustomDeploymentConfig
        {
            get
            {
                if (!_hasCustomDeploymentConfigChecked)
                {
                    var configPath = Path.Combine(GetConfigPath(), "自定义部署.json");
                    _hasCustomDeploymentConfig = File.Exists(configPath);
                    _hasCustomDeploymentConfigChecked = true;
                }
                return _hasCustomDeploymentConfig;
            }
        }

        public CustomDeploymentConfig? GetCustomDeploymentConfig()
        {
            var configPath = Path.Combine(GetConfigPath(), "自定义部署.json");

            if (!File.Exists(configPath))
            {
                return null;
            }

            try
            {
                var json = JsonOptionsProvider.ReadJsonFile(configPath);
                return JsonSerializer.Deserialize<CustomDeploymentConfig>(json, JsonOptionsProvider.Relaxed);
            }
            catch (Exception ex)
            {
                _logService.LogError($"加载自定义部署配置失败: {ex.Message}");
                return null;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    /// <summary>
    /// 部署配置服务接口 - 提供部署方案、软件库等配置的读取和管理
    /// </summary>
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
        string GetDataPath();
    }

    public class DeploymentConfigService : IDeploymentConfigService
    {
        private readonly string _localDataPath;
        private readonly ILogService _logService;
        private readonly object _lock = new();
        private Dictionary<string, SoftwareConfig> _softwareLib = new();
        private List<DeploymentCategory>? _cachedCategories;
        private List<SingleItemConfig>? _cachedSingleItems;
        private bool _isInitialized;

        public DeploymentConfigService(ILogService logService)
        {
            _logService = logService;
            _localDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.Paths.DataDir);
            _isInitialized = false;
            _hasCustomDeploymentConfig = new Lazy<bool>(() =>
                File.Exists(Path.Combine(GetConfigPath(), AppConstants.Paths.CustomDeployFile)));
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;
            LoadConfigs();
            _isInitialized = true;
        }

        private string GetConfigPath()
        {
            return Path.Combine(_localDataPath, AppConstants.Paths.ConfigDir);
        }

        private string GetPlansPath()
        {
            return Path.Combine(_localDataPath, AppConstants.Paths.PlansDir);
        }

        public async Task ReloadConfigsAsync()
        {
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
                    var softwareLibPath = Path.Combine(configPath, AppConstants.Paths.SoftwareLibFile);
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
                if (_cachedCategories != null) return new List<DeploymentCategory>(_cachedCategories);

                var categories = LoadDeploymentCategoriesInternal();
                _cachedCategories = categories;
                return new List<DeploymentCategory>(categories);
            }
        }

        private List<DeploymentCategory> LoadDeploymentCategoriesInternal()
        {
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

            return categories;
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
                if (_cachedSingleItems != null) return new List<SingleItemConfig>(_cachedSingleItems);

            var items = new List<SingleItemConfig>();
            var singleItemsPath = Path.Combine(GetConfigPath(), AppConstants.Paths.SingleItemFile);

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

            if (planType == AppConstants.Plans.OldComputer)
            {
                if (isWin10OrLater)
                {
                    message = "提示：当前系统为Windows 10或更高版本，建议使用\"" + AppConstants.Plans.NewComputer + "\"部署方案。";
                    _logService.LogWarning(message);
                }
                return true;
            }
            else if (planType == AppConstants.Plans.NewComputer)
            {
                if (!isWin10OrLater)
                {
                    message = "错误：新电脑部署方案仅支持Windows 10/11系统。当前系统版本过低，请使用\"" + AppConstants.Plans.OldComputer + "\"部署方案。";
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
                    AppConstants.Registry.WindowsNtCurrentVersion,
                    AppConstants.Registry.CurrentMajorVersionNumber, null) as int?;
                if (versionText.HasValue)
                    return versionText.Value >= AppConstants.Registry.Windows10MajorVersion;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Config] Windows版本检测失败: {ex.Message}");
            }

            var version = Environment.OSVersion.Version;
            return version.Major >= AppConstants.Registry.Windows10MajorVersion;
        }

        public SoftwareConfig? GetSoftwareConfig(string category, string file)
        {
            var key = $"{category}/{file}";
            return _softwareLib?.GetValueOrDefault(key);
        }

        public string GetDataPath()
        {
            return _localDataPath;
        }

        private readonly Lazy<bool> _hasCustomDeploymentConfig;

        public bool HasCustomDeploymentConfig => _hasCustomDeploymentConfig.Value;

        public CustomDeploymentConfig? GetCustomDeploymentConfig()
        {
            var configPath = Path.Combine(GetConfigPath(), AppConstants.Paths.CustomDeployFile);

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

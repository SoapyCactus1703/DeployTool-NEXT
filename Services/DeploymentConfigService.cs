using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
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
        RegistryItem? GetRegistryItem(string id);
        Task InitializeAsync();
        Task ReloadConfigsAsync();
        string GetDataPath();
    }

    [SupportedOSPlatform("windows")]
    public class DeploymentConfigService : IDeploymentConfigService
    {
        private readonly string _localDataPath;
        private readonly ILogService _logService;
        private readonly IConfigValidationService _validationService;
        private readonly object _lock = new();
        private Dictionary<string, RegistryItem> _registry = new();
        private Dictionary<string, SoftwareConfig> _softwareLib = new();
        private List<DeploymentCategory>? _cachedCategories;
        private List<SingleItemConfig>? _cachedSingleItems;
        private bool _isInitialized;

        public DeploymentConfigService(ILogService logService, IConfigValidationService validationService)
        {
            _logService = logService;
            _validationService = validationService;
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
                    var registryPath = Path.Combine(configPath, AppConstants.Paths.RegistryFile);

                    if (File.Exists(registryPath))
                    {
                        if (!HmacSignService.VerifySignature(registryPath))
                        {
                            _logService.LogError($"注册表签名校验失败: {registryPath}");
                        }

                        var registry = YamlOptionsProvider.LoadYamlFile<SoftwareRegistry>(registryPath);
                        if (registry?.Software != null)
                        {
                            _registry = registry.Software;
                            _softwareLib.Clear();

                            foreach (var kvp in registry.Software)
                            {
                                var item = kvp.Value;
                                if (!string.IsNullOrEmpty(item.Category) && !string.IsNullOrEmpty(item.File))
                                {
                                    var key = $"{item.Category}/{item.File}";
                                    _softwareLib[key] = new SoftwareConfig
                                    {
                                        Name = item.Name,
                                        SilentArgs = item.SilentArgs,
                                        InstallerType = item.InstallerType,
                                        CommandPrefix = item.CommandPrefix,
                                        WaitForExit = item.WaitForExit,
                                        TimeoutSeconds = item.TimeoutSeconds,
                                        InfFile = item.InfFile
                                    };
                                }
                            }

                            _logService.LogInfo($"已加载软件注册表，共 {_registry.Count} 项");
                        }
                    }
                    else
                    {
                        _logService.LogWarning($"注册表配置文件不存在: {registryPath}");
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

                foreach (var planFile in Directory.GetFiles(categoryDir, "*.yaml"))
                {
                    try
                    {
                        var planInfo = YamlOptionsProvider.LoadYamlFile<DeploymentPlanInfo>(planFile);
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
            var planPath = Path.Combine(GetPlansPath(), category, $"{name}.yaml");

            if (!File.Exists(planPath))
            {
                _logService.LogError($"部署方案不存在: {planPath}");
                return null;
            }

            try
            {
                if (!HmacSignService.VerifySignature(planPath))
                {
                    _logService.LogError($"部署方案签名校验失败: {planPath}");
                }

                var plan = YamlOptionsProvider.LoadYamlFile<DeploymentPlan>(planPath);
                if (plan != null)
                {
                    ResolvePlanRefs(plan);

                    var validationResult = _validationService.ValidateDeploymentPlan(plan);
                    if (validationResult.HasErrors)
                    {
                        _logService.LogError($"部署方案 '{plan.Name}' 验证失败:\n{validationResult.GetSummary()}");
                    }
                    if (validationResult.HasWarnings)
                    {
                        _logService.LogWarning($"部署方案 '{plan.Name}' 验证警告:\n{validationResult.GetSummary()}");
                    }
                }

                return plan;
            }
            catch (Exception ex)
            {
                _logService.LogError($"解析部署方案失败: {ex.Message}");
                return null;
            }
        }

        private void ResolvePlanRefs(DeploymentPlan plan)
        {
            if (plan.MsApps?.Apps != null)
            {
                foreach (var app in plan.MsApps.Apps)
                {
                    if (!string.IsNullOrEmpty(app.Ref) && _registry.TryGetValue(app.Ref, out var regItem))
                    {
                        app.Name = regItem.Name;
                        app.Directory = regItem.Directory ?? app.Directory;
                    }
                }
            }

            if (plan.Software != null)
            {
                foreach (var sw in plan.Software)
                {
                    if (!string.IsNullOrEmpty(sw.Ref) && _registry.TryGetValue(sw.Ref, out var regItem))
                    {
                        sw.Name = regItem.Name;
                        sw.Category = regItem.Category;
                        sw.File = regItem.File;
                    }
                }
            }

            if (plan.Optional != null)
            {
                ResolveOptionalItemRefs(plan.Optional.Browser);
                ResolveOptionalItemRefs(plan.Optional.Wps);
                ResolveOptionalItemRefs(plan.Optional.InputMethod);
                ResolveOptionalItemRefs(plan.Optional.Driver);
            }

            if (plan.FinalSteps != null)
            {
                ResolveStepItemRefs(plan.FinalSteps.Activation);
                ResolveStepItemRefs(plan.FinalSteps.Dotnet);
                ResolveStepItemRefs(plan.FinalSteps.ContextMenuOptimize);
                ResolveStepItemRefs(plan.FinalSteps.TimeSync);
                ResolveStepItemRefs(plan.FinalSteps.Security);
            }
        }

        private void ResolveOptionalItemRefs(OptionalItem? item)
        {
            if (item?.Options == null) return;
            foreach (var opt in item.Options)
            {
                ResolveOptionalOptionRef(opt);
            }
        }

        private void ResolveOptionalOptionRef(OptionalOption opt)
        {
            if (string.IsNullOrEmpty(opt.Ref)) return;
            if (_registry.TryGetValue(opt.Ref, out var regItem))
            {
                opt.Name = regItem.Name;
                opt.Category = regItem.Category;
                opt.File = regItem.File;
                opt.RequiresActivation = regItem.RequiresActivation;
            }
        }

        private void ResolveStepItemRefs(StepItem? step)
        {
            if (step == null) return;

            if (!string.IsNullOrEmpty(step.Ref) && _registry.TryGetValue(step.Ref, out var regItem))
            {
                step.Name = regItem.Name;
                step.Category = regItem.Category;
                step.File = regItem.File;
            }

            if (step.Options != null)
            {
                foreach (var opt in step.Options)
                {
                    ResolveOptionalOptionRef(opt);
                }
            }
        }

        public List<SingleItemConfig> GetSingleItems()
        {
            lock (_lock)
            {
                if (_cachedSingleItems != null) return new List<SingleItemConfig>(_cachedSingleItems);

                var items = LoadSingleItemsInternal();
                _cachedSingleItems = items;
                return new List<SingleItemConfig>(items);
            }
        }

        private List<SingleItemConfig> LoadSingleItemsInternal()
        {
            var items = new List<SingleItemConfig>();
            var configPath = GetConfigPath();
            var registryPath = Path.Combine(configPath, AppConstants.Paths.RegistryFile);

            if (!File.Exists(registryPath))
            {
                _logService.LogWarning("注册表配置文件不存在");
                return items;
            }

            try
            {
                var registry = YamlOptionsProvider.LoadYamlFile<SoftwareRegistry>(registryPath);
                if (registry?.SingleItems != null)
                {
                    foreach (var def in registry.SingleItems)
                    {
                        var item = new SingleItemConfig
                        {
                            Id = def.Id,
                            Description = def.Description,
                            Icon = def.Icon,
                            Optional = def.Optional
                        };

                        if (!string.IsNullOrEmpty(def.Ref) && _registry.TryGetValue(def.Ref, out var regItem))
                        {
                            item.Name = def.NameOverride ?? regItem.Name;
                            item.Category = def.CategoryOverride ?? regItem.Category;
                            item.File = def.FileOverride ?? regItem.File;
                            item.InstallerType = def.InstallerTypeOverride ?? regItem.InstallerType;
                        }
                        else
                        {
                            item.Name = def.NameOverride ?? def.Id;
                            item.Category = def.CategoryOverride ?? string.Empty;
                            item.File = def.FileOverride ?? string.Empty;
                            item.InstallerType = def.InstallerTypeOverride ?? string.Empty;
                        }

                        if (item.Optional?.Options != null)
                        {
                            foreach (var opt in item.Optional.Options)
                            {
                                ResolveOptionalOptionRef(opt);
                            }
                        }

                        var validationResult = _validationService.ValidateSingleItem(item);
                        if (validationResult.HasErrors)
                        {
                            _logService.LogError($"单项功能 '{item.Name}' 验证失败:\n{validationResult.GetSummary()}");
                        }

                        items.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                _logService.LogError($"加载单项功能配置失败: {ex.Message}");
            }

            return items;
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
            lock (_lock)
            {
                return _softwareLib?.GetValueOrDefault(key);
            }
        }

        public RegistryItem? GetRegistryItem(string id)
        {
            lock (_lock)
            {
                return _registry?.GetValueOrDefault(id);
            }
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
                if (!HmacSignService.VerifySignature(configPath))
                {
                    _logService.LogError($"自定义部署配置签名校验失败: {configPath}");
                }

                var config = YamlOptionsProvider.LoadYamlFile<CustomDeploymentConfig>(configPath);

                if (config != null)
                {
                    ResolveCustomDeployRefs(config);

                    var validationResult = _validationService.ValidateCustomDeploymentConfig(config);
                    if (validationResult.HasErrors)
                    {
                        _logService.LogError($"自定义部署配置验证失败:\n{validationResult.GetSummary()}");
                    }
                    if (validationResult.HasWarnings)
                    {
                        _logService.LogWarning($"自定义部署配置验证警告:\n{validationResult.GetSummary()}");
                    }
                }

                return config;
            }
            catch (Exception ex)
            {
                _logService.LogError($"加载自定义部署配置失败: {ex.Message}");
                return null;
            }
        }

        private void ResolveCustomDeployRefs(CustomDeploymentConfig config)
        {
            ResolvePlanItemRefs(config.CommonSoftware);
            ResolvePlanItemRefs(config.MsApps);
            ResolvePlanItemRefs(config.Scripts);

            if (config.OptionalComponents != null)
            {
                ResolveComponentGroupRefs(config.OptionalComponents.Browser);
                ResolveComponentGroupRefs(config.OptionalComponents.Wps);
                ResolveComponentGroupRefs(config.OptionalComponents.InputMethod);
                ResolveComponentGroupRefs(config.OptionalComponents.Security);
                ResolveComponentGroupRefs(config.OptionalComponents.Activation);
            }
        }

        private void ResolvePlanItemRefs(List<PlanItemRef>? items)
        {
            if (items == null) return;
            foreach (var item in items)
            {
                if (!string.IsNullOrEmpty(item.Ref) && _registry.TryGetValue(item.Ref, out var regItem))
                {
                    item.Name = regItem.Name;
                    item.Category = regItem.Category;
                    item.File = !string.IsNullOrEmpty(regItem.File) ? regItem.File : regItem.Directory ?? regItem.File;
                    item.InstallerType = regItem.InstallerType;
                }
            }
        }

        private void ResolveComponentGroupRefs(OptionalComponentGroup? group)
        {
            if (group?.Options == null) return;
            foreach (var opt in group.Options)
            {
                if (!string.IsNullOrEmpty(opt.Ref) && _registry.TryGetValue(opt.Ref, out var regItem))
                {
                    opt.Name = regItem.Name;
                    opt.Category = regItem.Category;
                    opt.File = regItem.File;
                    opt.RequiresActivation = regItem.RequiresActivation;
                }
            }
        }
    }
}

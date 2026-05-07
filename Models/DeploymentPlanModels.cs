using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 部署方案分类 - 用于对部署方案进行分类管理
    /// 对应 Data/Plans 目录下的子文件夹结构
    /// </summary>
    public class DeploymentCategory
    {
        /// <summary>分类内部名称（文件夹名）</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>分类显示名称（UI 展示用）</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>该分类下的所有部署方案列表</summary>
        [JsonPropertyName("plans")]
        public List<DeploymentPlanInfo> Plans { get; set; } = new();
    }

    /// <summary>
    /// 部署方案信息 - 从 JSON 配置文件读取的方案元数据
    /// 用于在 UI 中展示可选的部署方案列表
    /// </summary>
    public class DeploymentPlanInfo
    {
        /// <summary>方案内部名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>方案描述信息</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>方案版本号</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>所属分类</summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>方案类型（如"新电脑"、"旧电脑"）</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>配置文件名（不含扩展名）</summary>
        [JsonPropertyName("file_name")]
        public string FileName { get; set; } = string.Empty;

        [JsonPropertyName("not_adapted")]
        public JsonElement NotAdaptedRaw { get; set; } = default;

        [JsonIgnore]
        public bool IsNotAdapted => ParseNotAdaptedEnabled();

        [JsonIgnore]
        public string NotAdaptedMessage => ParseNotAdaptedMessage();

        [JsonIgnore]
        public bool NotAdaptedAllowContinue => ParseNotAdaptedAllowContinue();

        private NotAdaptedConfig? ParseNotAdaptedConfig()
        {
            if (NotAdaptedRaw.ValueKind == JsonValueKind.Object)
                return JsonSerializer.Deserialize<NotAdaptedConfig>(NotAdaptedRaw.GetRawText());
            return null;
        }

        private bool ParseNotAdaptedEnabled()
        {
            if (NotAdaptedRaw.ValueKind == JsonValueKind.True) return true;
            if (NotAdaptedRaw.ValueKind == JsonValueKind.False) return false;
            return ParseNotAdaptedConfig()?.Enabled ?? false;
        }

        private string ParseNotAdaptedMessage()
        {
            var config = ParseNotAdaptedConfig();
            return config?.Message ?? $"抱歉，{Name} 暂未适配，敬请期待后续版本更新。";
        }

        private bool ParseNotAdaptedAllowContinue()
        {
            return ParseNotAdaptedConfig()?.AllowContinue ?? false;
        }
    }

    public class NotAdaptedConfig
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("allow_continue")]
        public bool AllowContinue { get; set; }
    }

    /// <summary>
    /// 用户文件夹迁移配置
    /// </summary>
    public class MigrateUsersConfig
    {
        /// <summary>是否启用用户迁移</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>迁移提示文本</summary>
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = "是否迁移用户文件夹至 D 盘？";

        /// <summary>执行顺序（数值越小越先执行）</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    /// <summary>
    /// 部署方案主配置 - 定义完整的软件部署流程
    /// 对应 Data/Plans/{category}/{plan}.json 配置文件
    /// </summary>
    public class DeploymentPlan
    {
        /// <summary>方案名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>方案描述</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>方案版本</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>所属分类</summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>方案类型</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>用户文件夹迁移配置</summary>
        [JsonPropertyName("migrate_users")]
        public MigrateUsersConfig? MigrateUsers { get; set; }

        /// <summary>Microsoft 应用商店应用配置</summary>
        [JsonPropertyName("ms_apps")]
        public MsAppsConfig? MsApps { get; set; }

        /// <summary>常规软件安装列表（按顺序执行）</summary>
        [JsonPropertyName("software")]
        public List<SoftwareItem> Software { get; set; } = new();

        /// <summary>可选软件配置（用户可选择）</summary>
        [JsonPropertyName("optional")]
        public OptionalConfig? Optional { get; set; }

        /// <summary>最终步骤配置（激活、优化等）</summary>
        [JsonPropertyName("final_steps")]
        public FinalStepsConfig? FinalSteps { get; set; }
    }

    /// <summary>
    /// Microsoft 应用商店应用配置
    /// </summary>
    public class MsAppsConfig
    {
        /// <summary>是否启用 MS 应用安装</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>要安装的 MS 应用列表</summary>
        [JsonPropertyName("apps")]
        public List<MsAppItem> Apps { get; set; } = new();
    }

    /// <summary>
    /// Microsoft 应用商店应用项
    /// </summary>
    public class MsAppItem
    {
        /// <summary>应用名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>应用目录名（位于 Data/Files/MsApps 下）</summary>
        [JsonPropertyName("directory")]
        public string Directory { get; set; } = string.Empty;

        /// <summary>安装顺序</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    /// <summary>
    /// 软件安装项 - 定义单个软件的安装信息
    /// </summary>
    public class SoftwareItem
    {
        /// <summary>软件分类（对应软件库中的 category）</summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>安装文件名（位于 Data/Files/{category} 下）</summary>
        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        /// <summary>软件显示名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>安装顺序</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }
    }
}

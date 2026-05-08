using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 自定义部署配置 - 用于"自定义部署"功能的完整配置
    /// 对应 Data/Config/自定义部署.json
    /// </summary>
    public class CustomDeploymentConfig
    {
        /// <summary>配置版本</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>配置描述</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>常用软件列表</summary>
        [JsonPropertyName("commonSoftware")]
        public List<SelectableSoftwareConfig> CommonSoftware { get; set; } = new();

        /// <summary>Microsoft 应用商店应用列表</summary>
        [JsonPropertyName("msApps")]
        public List<SelectableSoftwareConfig> MsApps { get; set; } = new();

        /// <summary>脚本列表</summary>
        [JsonPropertyName("scripts")]
        public List<SelectableSoftwareConfig> Scripts { get; set; } = new();

        /// <summary>可选组件配置</summary>
        [JsonPropertyName("optionalComponents")]
        public OptionalComponentsConfig? OptionalComponents { get; set; }

        [JsonPropertyName("not_adapted")]
        public JsonElement NotAdaptedRaw { get; set; } = default;

        [JsonIgnore]
        public bool IsNotAdapted
        {
            get
            {
                if (NotAdaptedRaw.ValueKind == JsonValueKind.True) return true;
                if (NotAdaptedRaw.ValueKind == JsonValueKind.False) return false;
                if (NotAdaptedRaw.ValueKind == JsonValueKind.Object)
                    return JsonSerializer.Deserialize<NotAdaptedConfig>(NotAdaptedRaw.GetRawText())?.Enabled ?? false;
                return false;
            }
        }

        [JsonIgnore]
        public string NotAdaptedMessage
        {
            get
            {
                if (NotAdaptedRaw.ValueKind == JsonValueKind.Object)
                {
                    var config = JsonSerializer.Deserialize<NotAdaptedConfig>(NotAdaptedRaw.GetRawText());
                    if (!string.IsNullOrEmpty(config?.Message)) return config.Message;
                }
                return "抱歉，自定义部署暂未适配，敬请期待后续版本更新。";
            }
        }

        [JsonIgnore]
        public bool NotAdaptedAllowContinue
        {
            get
            {
                if (NotAdaptedRaw.ValueKind == JsonValueKind.Object)
                    return JsonSerializer.Deserialize<NotAdaptedConfig>(NotAdaptedRaw.GetRawText())?.AllowContinue ?? false;
                return false;
            }
        }
    }

    /// <summary>
    /// 可选择软件配置 - 自定义部署中可选的软件项
    /// </summary>
    public class SelectableSoftwareConfig
    {
        /// <summary>软件名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>软件分类</summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>安装文件名</summary>
        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        /// <summary>安装器类型（可选）</summary>
        [JsonPropertyName("installerType")]
        public string? InstallerType { get; set; }

        /// <summary>安装顺序</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    /// <summary>
    /// 可选组件配置 - 包含各类可选组件（浏览器、WPS 等）
    /// </summary>
    public class OptionalComponentsConfig
    {
        /// <summary>浏览器组件</summary>
        [JsonPropertyName("browser")]
        public OptionalComponentGroup? Browser { get; set; }

        /// <summary>WPS Office 组件</summary>
        [JsonPropertyName("wps")]
        public OptionalComponentGroup? Wps { get; set; }

        /// <summary>输入法组件</summary>
        [JsonPropertyName("inputMethod")]
        public OptionalComponentGroup? InputMethod { get; set; }

        /// <summary>安全软件组件</summary>
        [JsonPropertyName("security")]
        public OptionalComponentGroup? Security { get; set; }

        /// <summary>激活组件</summary>
        [JsonPropertyName("activation")]
        public OptionalComponentGroup? Activation { get; set; }
    }

    /// <summary>
    /// 可选组件组 - 定义一类可选组件的集合
    /// </summary>
    public class OptionalComponentGroup
    {
        /// <summary>提示文本</summary>
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        /// <summary>可选组件选项列表</summary>
        [JsonPropertyName("options")]
        public List<OptionalComponentOption> Options { get; set; } = new();
    }

    /// <summary>
    /// 可选组件选项 - 具体的组件选项
    /// </summary>
    public class OptionalComponentOption
    {
        /// <summary>组件名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>所属分类（可选）</summary>
        [JsonPropertyName("category")]
        public string? Category { get; set; }

        /// <summary>安装文件名</summary>
        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        /// <summary>是否需要激活</summary>
        [JsonPropertyName("requiresActivation")]
        public bool RequiresActivation { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; } = 100;
    }
}

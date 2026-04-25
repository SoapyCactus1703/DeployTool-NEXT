using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 可选软件配置 - 定义用户在部署过程中可选择的软件
    /// </summary>
    public class OptionalConfig
    {
        /// <summary>浏览器选项</summary>
        [JsonPropertyName("browser")]
        public OptionalItem? Browser { get; set; }

        /// <summary>WPS Office 选项</summary>
        [JsonPropertyName("wps")]
        public OptionalItem? Wps { get; set; }

        /// <summary>输入法选项</summary>
        [JsonPropertyName("input_method")]
        public OptionalItem? InputMethod { get; set; }

        /// <summary>驱动选项</summary>
        [JsonPropertyName("driver")]
        public DriverOptionalItem? Driver { get; set; }
    }

    /// <summary>
    /// 可选项基类 - 定义可选软件的基本属性
    /// </summary>
    public class OptionalItemBase
    {
        /// <summary>提示文本</summary>
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        /// <summary>是否必选</summary>
        [JsonPropertyName("required")]
        public bool Required { get; set; }

        /// <summary>是否支持多选</summary>
        [JsonPropertyName("multi_select")]
        public bool MultiSelect { get; set; }

        /// <summary>执行顺序</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }

        /// <summary>可选选项列表</summary>
        [JsonPropertyName("options")]
        public List<OptionalOption> Options { get; set; } = new();
    }

    /// <summary>
    /// 普通可选项（浏览器、WPS、输入法等）
    /// </summary>
    public class OptionalItem : OptionalItemBase
    {
    }

    /// <summary>
    /// 驱动可选项 - 额外支持.NET 安装配置
    /// </summary>
    public class DriverOptionalItem : OptionalItemBase
    {
        /// <summary>是否安装.NET Framework</summary>
        [JsonPropertyName("install_dotnet")]
        public bool InstallDotnet { get; set; }
    }

    /// <summary>
    /// 可选选项 - 具体的软件选项
    /// </summary>
    public class OptionalOption : CategorizedDeployItemBase
    {
        /// <summary>是否需要激活</summary>
        [JsonPropertyName("requires_activation")]
        public bool RequiresActivation { get; set; }
    }
}

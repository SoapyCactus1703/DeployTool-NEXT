using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 单项功能配置列表 - 用于"单项功能"页面
    /// </summary>
    public class SingleItemsConfig
    {
        /// <summary>单项功能列表</summary>
        [JsonPropertyName("single_items")]
        public List<SingleItemConfig>? SingleItemsList { get; set; }
    }

    /// <summary>
    /// 单项功能配置 - 定义单个功能（如激活工具、系统优化等）
    /// 对应 Data/Config/单项功能.json
    /// </summary>
    public class SingleItemConfig : InstallableItemBase
    {
        /// <summary>功能唯一标识符</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>功能描述</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>图标路径或名称</summary>
        [JsonPropertyName("icon")]
        public string Icon { get; set; } = string.Empty;

        /// <summary>可选配置（如果该功能有选项）</summary>
        [JsonPropertyName("optional")]
        public OptionalItem? Optional { get; set; }
    }
}

using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 部署项基类 - 所有部署相关配置的抽象基类
    /// </summary>
    public abstract class DeployItemBase
    {
        /// <summary>名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>执行顺序（数值越小越先执行）</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }

        /// <summary>文件名</summary>
        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;
    }

    /// <summary>
    /// 带分类的部署项基类 - 在 DeployItemBase 基础上增加分类属性
    /// </summary>
    public abstract class CategorizedDeployItemBase : DeployItemBase
    {
        /// <summary>所属分类（用于定位文件路径）</summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;
    }

    /// <summary>
    /// 可安装部署项基类 - 在 CategorizedDeployItemBase 基础上增加安装器类型
    /// 用于需要执行的软件/脚本/驱动等
    /// </summary>
    public abstract class InstallableItemBase : CategorizedDeployItemBase
    {
        /// <summary>安装器类型（nsis/inno/msi/batch 等）</summary>
        [JsonPropertyName("installer_type")]
        public string InstallerType { get; set; } = string.Empty;
    }
}

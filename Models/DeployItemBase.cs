using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public abstract class DeployItemBase
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;
    }

    public abstract class CategorizedDeployItemBase : DeployItemBase
    {
        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;
    }

    public abstract class InstallableItemBase : CategorizedDeployItemBase
    {
        [YamlMember(Alias = "installer_type")]
        public string InstallerType { get; set; } = string.Empty;
    }
}

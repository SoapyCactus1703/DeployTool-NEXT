using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class SingleItemsConfig
    {
        [YamlMember(Alias = "single_items")]
        public List<SingleItemConfig>? SingleItemsList { get; set; }
    }

    public class SingleItemConfig
    {
        [YamlMember(Alias = "id")]
        public string Id { get; set; } = string.Empty;

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "icon")]
        public string Icon { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "installer_type")]
        public string InstallerType { get; set; } = string.Empty;

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "optional")]
        public OptionalItem? Optional { get; set; }
    }
}

using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public interface ISelectableItem
    {
        string? Prompt { get; }
        List<OptionalOption>? Options { get; }
    }

    public class OptionalConfig
    {
        [YamlMember(Alias = "browser")]
        public OptionalItem? Browser { get; set; }

        [YamlMember(Alias = "wps")]
        public OptionalItem? Wps { get; set; }

        [YamlMember(Alias = "input_method")]
        public OptionalItem? InputMethod { get; set; }

        [YamlMember(Alias = "driver")]
        public OptionalItem? Driver { get; set; }
    }

    public class OptionalItemBase : ISelectableItem
    {
        [YamlMember(Alias = "prompt")]
        public string Prompt { get; set; } = string.Empty;

        [YamlMember(Alias = "required")]
        public bool Required { get; set; }

        [YamlMember(Alias = "multi_select")]
        public bool MultiSelect { get; set; }

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "options")]
        public List<OptionalOption> Options { get; set; } = new();
    }

    public class OptionalItem : OptionalItemBase
    {
    }

    public class OptionalOption
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "requires_activation")]
        public bool RequiresActivation { get; set; }

        [YamlMember(Alias = "order")]
        public int Order { get; set; } = 100;
    }
}

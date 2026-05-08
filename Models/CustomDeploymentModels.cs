using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class CustomDeploymentConfig
    {
        [YamlMember(Alias = "version")]
        public string Version { get; set; } = string.Empty;

        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "not_adapted")]
        public NotAdaptedConfig? NotAdapted { get; set; }

        [YamlMember(Alias = "common_software")]
        public List<PlanItemRef> CommonSoftware { get; set; } = new();

        [YamlMember(Alias = "ms_apps")]
        public List<PlanItemRef> MsApps { get; set; } = new();

        [YamlMember(Alias = "scripts")]
        public List<PlanItemRef> Scripts { get; set; } = new();

        [YamlMember(Alias = "optional_components")]
        public OptionalComponentsConfig? OptionalComponents { get; set; }

        [YamlIgnore]
        public bool IsNotAdapted => NotAdapted?.Enabled ?? false;

        [YamlIgnore]
        public string NotAdaptedMessage => NotAdapted?.Message ?? "抱歉，自定义部署暂未适配，敬请期待后续版本更新。";

        [YamlIgnore]
        public bool NotAdaptedAllowContinue => NotAdapted?.AllowContinue ?? false;
    }

    public class PlanItemRef
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "installer_type")]
        public string? InstallerType { get; set; }

        [YamlMember(Alias = "order")]
        public int Order { get; set; }
    }

    public class OptionalComponentsConfig
    {
        [YamlMember(Alias = "browser")]
        public OptionalComponentGroup? Browser { get; set; }

        [YamlMember(Alias = "wps")]
        public OptionalComponentGroup? Wps { get; set; }

        [YamlMember(Alias = "input_method")]
        public OptionalComponentGroup? InputMethod { get; set; }

        [YamlMember(Alias = "security")]
        public OptionalComponentGroup? Security { get; set; }

        [YamlMember(Alias = "activation")]
        public OptionalComponentGroup? Activation { get; set; }
    }

    public class OptionalComponentGroup
    {
        [YamlMember(Alias = "prompt")]
        public string Prompt { get; set; } = string.Empty;

        [YamlMember(Alias = "options")]
        public List<OptionalComponentOption> Options { get; set; } = new();
    }

    public class OptionalComponentOption
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string? Category { get; set; }

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "requires_activation")]
        public bool RequiresActivation { get; set; }

        [YamlMember(Alias = "order")]
        public int Order { get; set; } = 100;
    }
}

using System.Collections.Generic;
using System.Collections.ObjectModel;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public interface INotAdapted
    {
        NotAdaptedConfig? NotAdapted { get; }
        string Name { get; }

        bool IsNotAdapted => NotAdapted?.Enabled ?? false;

        string NotAdaptedMessage => NotAdapted?.Message ?? $"抱歉，{Name} 暂未适配，敬请期待后续版本更新。";

        bool NotAdaptedAllowContinue => NotAdapted?.AllowContinue ?? false;
    }

    public class DeploymentCategory
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "display_name")]
        public string DisplayName { get; set; } = string.Empty;

        [YamlMember(Alias = "plans")]
        public List<DeploymentPlanInfo> Plans { get; set; } = new();

        [YamlIgnore]
        public ObservableCollection<DeploymentPlanInfo> ObservablePlans { get; set; } = new();
    }

    public class DeploymentPlanInfo : INotAdapted
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "version")]
        public string Version { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "type")]
        public string Type { get; set; } = string.Empty;

        [YamlIgnore]
        public string FileName { get; set; } = string.Empty;

        [YamlMember(Alias = "brand")]
        public string? Brand { get; set; }

        [YamlMember(Alias = "not_adapted")]
        public NotAdaptedConfig? NotAdapted { get; set; }
    }

    public class NotAdaptedConfig
    {
        [YamlMember(Alias = "enabled")]
        public bool Enabled { get; set; }

        [YamlMember(Alias = "message")]
        public string? Message { get; set; }

        [YamlMember(Alias = "allow_continue")]
        public bool AllowContinue { get; set; }
    }

    public class MigrateUsersConfig
    {
        [YamlMember(Alias = "enabled")]
        public bool Enabled { get; set; }

        [YamlMember(Alias = "prompt")]
        public string Prompt { get; set; } = "是否迁移用户文件夹至 D 盘？";

        [YamlMember(Alias = "order")]
        public int Order { get; set; }
    }

    public class DeploymentPlan
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "version")]
        public string Version { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "type")]
        public string Type { get; set; } = string.Empty;

        [YamlMember(Alias = "execution_mode")]
        public string ExecutionMode { get; set; } = "sequential";

        [YamlMember(Alias = "not_adapted")]
        public NotAdaptedConfig? NotAdapted { get; set; }

        [YamlMember(Alias = "migrate_users")]
        public MigrateUsersConfig? MigrateUsers { get; set; }

        [YamlMember(Alias = "ms_apps")]
        public MsAppsConfig? MsApps { get; set; }

        [YamlMember(Alias = "software")]
        public List<SoftwareItem> Software { get; set; } = new();

        [YamlMember(Alias = "optional")]
        public OptionalConfig? Optional { get; set; }

        [YamlMember(Alias = "final_steps")]
        public FinalStepsConfig? FinalSteps { get; set; }
    }

    public class MsAppsConfig
    {
        [YamlMember(Alias = "enabled")]
        public bool Enabled { get; set; }

        [YamlMember(Alias = "apps")]
        public List<MsAppItem> Apps { get; set; } = new();

        [YamlMember(Alias = "note")]
        public string? Note { get; set; }
    }

    public class MsAppItem
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "directory")]
        public string Directory { get; set; } = string.Empty;

        [YamlMember(Alias = "order")]
        public int Order { get; set; }
    }

    public class SoftwareItem
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "required")]
        public bool Required { get; set; } = true;

        [YamlMember(Alias = "note")]
        public string? Note { get; set; }
    }
}

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class DeploymentCategory
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public List<DeploymentPlanInfo> Plans { get; set; } = new();
    }

    public class DeploymentPlanInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
    }

    public class MigrateUsersConfig
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = "是否迁移用户文件夹至D盘？";

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    public class DeploymentPlan
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("migrate_users")]
        public MigrateUsersConfig? MigrateUsers { get; set; }

        [JsonPropertyName("ms_apps")]
        public MsAppsConfig? MsApps { get; set; }

        [JsonPropertyName("software")]
        public List<SoftwareItem> Software { get; set; } = new();

        [JsonPropertyName("optional")]
        public OptionalConfig? Optional { get; set; }

        [JsonPropertyName("final_steps")]
        public FinalStepsConfig? FinalSteps { get; set; }
    }

    public class MsAppsConfig
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("apps")]
        public List<MsAppItem> Apps { get; set; } = new();
    }

    public class MsAppItem
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("directory")]
        public string Directory { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    public class SoftwareItem
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }
}

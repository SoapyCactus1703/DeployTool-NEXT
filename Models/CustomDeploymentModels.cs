using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class CustomDeploymentConfig
    {
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("commonSoftware")]
        public List<SelectableSoftwareConfig> CommonSoftware { get; set; } = new();

        [JsonPropertyName("msApps")]
        public List<SelectableSoftwareConfig> MsApps { get; set; } = new();

        [JsonPropertyName("scripts")]
        public List<SelectableSoftwareConfig> Scripts { get; set; } = new();

        [JsonPropertyName("optionalComponents")]
        public OptionalComponentsConfig? OptionalComponents { get; set; }
    }

    public class SelectableSoftwareConfig
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("installerType")]
        public string? InstallerType { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    public class OptionalComponentsConfig
    {
        [JsonPropertyName("browser")]
        public OptionalComponentGroup? Browser { get; set; }

        [JsonPropertyName("wps")]
        public OptionalComponentGroup? Wps { get; set; }

        [JsonPropertyName("inputMethod")]
        public OptionalComponentGroup? InputMethod { get; set; }

        [JsonPropertyName("security")]
        public OptionalComponentGroup? Security { get; set; }

        [JsonPropertyName("activation")]
        public OptionalComponentGroup? Activation { get; set; }
    }

    public class OptionalComponentGroup
    {
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        [JsonPropertyName("options")]
        public List<OptionalComponentOption> Options { get; set; } = new();
    }

    public class OptionalComponentOption
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string? Category { get; set; }

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("requiresActivation")]
        public bool RequiresActivation { get; set; }
    }
}

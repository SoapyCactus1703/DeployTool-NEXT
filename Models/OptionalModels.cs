using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class OptionalConfig
    {
        [JsonPropertyName("browser")]
        public OptionalItem? Browser { get; set; }

        [JsonPropertyName("wps")]
        public OptionalItem? Wps { get; set; }

        [JsonPropertyName("input_method")]
        public OptionalItem? InputMethod { get; set; }

        [JsonPropertyName("driver")]
        public DriverOptionalItem? Driver { get; set; }
    }

    public class OptionalItemBase
    {
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        [JsonPropertyName("required")]
        public bool Required { get; set; }

        [JsonPropertyName("multi_select")]
        public bool MultiSelect { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("options")]
        public List<OptionalOption> Options { get; set; } = new();
    }

    public class OptionalItem : OptionalItemBase
    {
    }

    public class DriverOptionalItem : OptionalItemBase
    {
        [JsonPropertyName("install_dotnet")]
        public bool InstallDotnet { get; set; }
    }

    public class OptionalOption
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("requires_activation")]
        public bool RequiresActivation { get; set; }
    }
}

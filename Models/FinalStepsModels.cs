using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class FinalStepsConfig
    {
        [JsonPropertyName("activation")]
        public ActivationItem? Activation { get; set; }

        [JsonPropertyName("driver")]
        public DriverStepConfig? Driver { get; set; }

        [JsonPropertyName("dotnet")]
        public DotnetItem? Dotnet { get; set; }

        [JsonPropertyName("context_menu_optimize")]
        public ContextMenuOptimizeItem? ContextMenuOptimize { get; set; }

        [JsonPropertyName("time_sync")]
        public TimeSyncItem? TimeSync { get; set; }

        [JsonPropertyName("security")]
        public SecurityItem? Security { get; set; }
    }

    public class ActivationItem
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    public class DriverStepConfig
    {
        [JsonPropertyName("intel_auto_detect")]
        public IntelAutoDetectStep? IntelAutoDetect { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    public class IntelDriverOption
    {
        public int[] CpuGenerationRange { get; set; } = Array.Empty<int>();
        public string Category { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public class IntelAutoDetectStep
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("detection_method")]
        public string DetectionMethod { get; set; } = string.Empty;

        [JsonPropertyName("prerequisite")]
        public PrerequisiteItem? Prerequisite { get; set; }

        [JsonPropertyName("options")]
        public List<IntelDriverOption> Options { get; set; } = new();

        [JsonPropertyName("fallback")]
        public string Fallback { get; set; } = string.Empty;
    }

    public class PrerequisiteItem
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class ContextMenuOptimizeItem
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    public class SecurityItem : OptionalItemBase
    {
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    public class DotnetItem
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    public class TimeSyncItem
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }
}

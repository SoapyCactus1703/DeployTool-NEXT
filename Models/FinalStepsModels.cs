using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class FinalStepsConfig
    {
        [YamlMember(Alias = "activation")]
        public StepItem? Activation { get; set; }

        [YamlMember(Alias = "driver")]
        public DriverStepConfig? Driver { get; set; }

        [YamlMember(Alias = "dotnet")]
        public StepItem? Dotnet { get; set; }

        [YamlMember(Alias = "context_menu_optimize")]
        public StepItem? ContextMenuOptimize { get; set; }

        [YamlMember(Alias = "time_sync")]
        public StepItem? TimeSync { get; set; }

        [YamlMember(Alias = "security")]
        public StepItem? Security { get; set; }
    }

    public class StepItem : ISelectableItem
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "enabled")]
        public bool? Enabled { get; set; }

        [YamlMember(Alias = "note")]
        public string? Note { get; set; }

        [YamlMember(Alias = "prompt")]
        public string? Prompt { get; set; }

        [YamlMember(Alias = "required")]
        public bool Required { get; set; }

        [YamlMember(Alias = "multi_select")]
        public bool MultiSelect { get; set; }

        [YamlMember(Alias = "options")]
        public List<OptionalOption>? Options { get; set; }

        [YamlIgnore]
        public bool IsOptional => !string.IsNullOrEmpty(Prompt);
    }

    public class DriverStepConfig
    {
        [YamlMember(Alias = "intel_auto_detect")]
        public IntelAutoDetectStep? IntelAutoDetect { get; set; }

        [YamlMember(Alias = "order")]
        public int Order { get; set; }

        [YamlMember(Alias = "note")]
        public string Note { get; set; } = string.Empty;
    }

    public class IntelAutoDetectStep
    {
        [YamlMember(Alias = "enabled")]
        public bool Enabled { get; set; }

        [YamlMember(Alias = "detection_method")]
        public string DetectionMethod { get; set; } = string.Empty;

        [YamlMember(Alias = "prerequisite")]
        public StepItem? Prerequisite { get; set; }

        [YamlMember(Alias = "options")]
        public List<StepItem> Options { get; set; } = new();

        [YamlMember(Alias = "fallback")]
        public string Fallback { get; set; } = string.Empty;
    }
}

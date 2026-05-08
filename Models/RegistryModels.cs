using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class SoftwareRegistry
    {
        [YamlMember(Alias = "version")]
        public string Version { get; set; } = string.Empty;

        [YamlMember(Alias = "software")]
        public Dictionary<string, RegistryItem> Software { get; set; } = new();

        [YamlMember(Alias = "installer_types")]
        public Dictionary<string, InstallerTypeDefinition>? InstallerTypes { get; set; }

        [YamlMember(Alias = "archive_config")]
        public ArchiveConfig? ArchiveConfig { get; set; }

        [YamlMember(Alias = "execution_config")]
        public ExecutionConfig? ExecutionConfig { get; set; }

        [YamlMember(Alias = "single_items")]
        public List<SingleItemDef>? SingleItems { get; set; }
    }

    public class RegistryItem
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string Category { get; set; } = string.Empty;

        [YamlMember(Alias = "file")]
        public string File { get; set; } = string.Empty;

        [YamlMember(Alias = "directory")]
        public string? Directory { get; set; }

        [YamlMember(Alias = "silent_args")]
        public string SilentArgs { get; set; } = string.Empty;

        [YamlMember(Alias = "installer_type")]
        public string InstallerType { get; set; } = string.Empty;

        [YamlMember(Alias = "command_prefix")]
        public string CommandPrefix { get; set; } = string.Empty;

        [YamlMember(Alias = "wait_for_exit")]
        public bool WaitForExit { get; set; } = true;

        [YamlMember(Alias = "timeout_seconds")]
        public int TimeoutSeconds { get; set; } = 300;

        [YamlMember(Alias = "inf_file")]
        public string InfFile { get; set; } = string.Empty;

        [YamlMember(Alias = "requires_activation")]
        public bool RequiresActivation { get; set; }

        [YamlMember(Alias = "is_prerequisite")]
        public bool IsPrerequisite { get; set; }

        [YamlMember(Alias = "cpu_generation")]
        public CpuGenerationRange? CpuGeneration { get; set; }

        [YamlMember(Alias = "note")]
        public string? Note { get; set; }
    }

    public class CpuGenerationRange
    {
        [YamlMember(Alias = "min")]
        public int Min { get; set; }

        [YamlMember(Alias = "max")]
        public int Max { get; set; }
    }

    public class InstallerTypeDefinition
    {
        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "default_args")]
        public string? DefaultArgs { get; set; }

        [YamlMember(Alias = "command_prefix")]
        public string? CommandPrefix { get; set; }

        [YamlMember(Alias = "process_detection")]
        public string? ProcessDetection { get; set; }

        [YamlMember(Alias = "install_command")]
        public string? InstallCommand { get; set; }

        [YamlMember(Alias = "script_path")]
        public string? ScriptPath { get; set; }

        [YamlMember(Alias = "requires_manual_extract")]
        public bool RequiresManualExtract { get; set; }
    }

    public class ArchiveConfig
    {
        [YamlMember(Alias = "supported_extensions")]
        public List<string>? SupportedExtensions { get; set; }

        [YamlMember(Alias = "default_extract_path")]
        public string? DefaultExtractPath { get; set; }

        [YamlMember(Alias = "auto_detect_installer")]
        public bool AutoDetectInstaller { get; set; } = true;

        [YamlMember(Alias = "installer_patterns")]
        public List<string>? InstallerPatterns { get; set; }
    }

    public class ExecutionConfig
    {
        [YamlMember(Alias = "sequential_install")]
        public bool SequentialInstall { get; set; } = true;

        [YamlMember(Alias = "max_concurrent_installs")]
        public int MaxConcurrentInstalls { get; set; } = 1;

        [YamlMember(Alias = "retry_count")]
        public int RetryCount { get; set; } = 2;

        [YamlMember(Alias = "retry_delay_seconds")]
        public int RetryDelaySeconds { get; set; } = 5;

        [YamlMember(Alias = "check_interval_ms")]
        public int CheckIntervalMs { get; set; } = 500;
    }

    public class SingleItemDef
    {
        [YamlMember(Alias = "ref")]
        public string? Ref { get; set; }

        [YamlMember(Alias = "id")]
        public string Id { get; set; } = string.Empty;

        [YamlMember(Alias = "name")]
        public string? NameOverride { get; set; }

        [YamlMember(Alias = "description")]
        public string Description { get; set; } = string.Empty;

        [YamlMember(Alias = "icon")]
        public string Icon { get; set; } = string.Empty;

        [YamlMember(Alias = "category")]
        public string? CategoryOverride { get; set; }

        [YamlMember(Alias = "file")]
        public string? FileOverride { get; set; }

        [YamlMember(Alias = "installer_type")]
        public string? InstallerTypeOverride { get; set; }

        [YamlMember(Alias = "optional")]
        public OptionalItem? Optional { get; set; }
    }
}

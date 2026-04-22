using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class SoftwareConfig
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("silent_args")]
        public string SilentArgs { get; set; } = string.Empty;

        [JsonPropertyName("installer_type")]
        public string InstallerType { get; set; } = string.Empty;

        [JsonPropertyName("command_prefix")]
        public string CommandPrefix { get; set; } = string.Empty;

        [JsonPropertyName("wait_for_exit")]
        public bool WaitForExit { get; set; } = true;

        [JsonPropertyName("timeout_seconds")]
        public int TimeoutSeconds { get; set; } = 300;

        [JsonPropertyName("inf_file")]
        public string InfFile { get; set; } = string.Empty;
    }
}

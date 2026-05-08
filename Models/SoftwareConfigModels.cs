using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class SoftwareConfig
    {
        [YamlMember(Alias = "name")]
        public string Name { get; set; } = string.Empty;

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
    }
}

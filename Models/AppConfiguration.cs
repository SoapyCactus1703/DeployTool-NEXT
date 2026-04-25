using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class AppConfiguration
    {
        [JsonPropertyName("network")]
        public NetworkConfig Network { get; set; } = new();

        [JsonPropertyName("wps_activation")]
        public WpsActivationConfig WpsActivation { get; set; } = new();

        [JsonPropertyName("update")]
        public UpdateConfig? Update { get; set; }

        [JsonPropertyName("pawnio")]
        public PawnIOConfig PawnIO { get; set; } = new();

        [JsonPropertyName("drivers")]
        public DriversConfig Drivers { get; set; } = new();

        [JsonPropertyName("appearance")]
        public AppearanceConfig Appearance { get; set; } = new();
    }

    public class NetworkConfig
    {
        [JsonPropertyName("server_ip")]
        public string ServerIp { get; set; } = string.Empty;

        [JsonPropertyName("share_name")]
        public string ShareName { get; set; } = string.Empty;

        [JsonPropertyName("local_cache_path")]
        public string LocalCachePath { get; set; } = string.Empty;
    }

    public class WpsActivationConfig
    {
        /// <summary>
        /// 激活码（可能是加密的）
        /// </summary>
        [JsonPropertyName("activation_key")]
        public string ActivationKey { get; set; } = string.Empty;

        /// <summary>
        /// 是否已加密
        /// </summary>
        [JsonPropertyName("encrypted")]
        public bool Encrypted { get; set; }
    }

    public class UpdateConfig
    {
        [JsonPropertyName("gitee_repo")]
        public string GiteeRepo { get; set; } = string.Empty;
    }

    public class PawnIOConfig
    {
        [JsonPropertyName("uninstall_paths")]
        public List<string> UninstallPaths { get; set; } = new();
    }

    public class DriversConfig
    {
        [JsonPropertyName("sdio_executables")]
        public List<string> SdioExecutables { get; set; } = new();

        [JsonPropertyName("driver_360_filename")]
        public string Driver360Filename { get; set; } = string.Empty;
    }

    public class AppearanceConfig
    {
        [JsonPropertyName("theme")]
        public string Theme { get; set; } = "light";
    }
}

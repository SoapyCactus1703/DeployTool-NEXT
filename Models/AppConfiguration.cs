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
        public UpdateConfig Update { get; set; } = new();

        [JsonPropertyName("pawnio")]
        public PawnIOConfig PawnIO { get; set; } = new();

        [JsonPropertyName("drivers")]
        public DriversConfig Drivers { get; set; } = new();

        [JsonPropertyName("timing")]
        public TimingConfig Timing { get; set; } = new();

        [JsonPropertyName("install")]
        public InstallConfig Install { get; set; } = new();

        [JsonPropertyName("log")]
        public LogConfig Log { get; set; } = new();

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
        [JsonPropertyName("activation_key")]
        public string ActivationKey { get; set; } = string.Empty;

        [JsonPropertyName("encrypted")]
        public bool Encrypted { get; set; }
    }

    public class UpdateConfig
    {
        [JsonPropertyName("gitee_repo")]
        public string GiteeRepo { get; set; } = string.Empty;

        [JsonPropertyName("api_base_url")]
        public string ApiBaseUrl { get; set; } = "https://gitee.com/api/v5";

        [JsonPropertyName("release_url_template")]
        public string ReleaseUrlTemplate { get; set; } = "https://gitee.com/{0}/releases";

        [JsonPropertyName("user_agent")]
        public string UserAgent { get; set; } = "SmartDeployTool-Updater";

        [JsonPropertyName("default_release_notes")]
        public string DefaultReleaseNotes { get; set; } = "暂无更新说明";

        [JsonPropertyName("check_delay_ms")]
        public int CheckDelayMs { get; set; } = 3000;

        [JsonPropertyName("http_timeout_minutes")]
        public int HttpTimeoutMinutes { get; set; } = 10;
    }

    public class PawnIOConfig
    {
        [JsonPropertyName("uninstall_paths")]
        public List<string> UninstallPaths { get; set; } = new();

        [JsonPropertyName("wait_ms")]
        public int WaitMs { get; set; } = 2000;

        [JsonPropertyName("short_wait_ms")]
        public int ShortWaitMs { get; set; } = 1000;

        [JsonPropertyName("max_retries")]
        public int MaxRetries { get; set; } = 3;

        [JsonPropertyName("install_args")]
        public string InstallArgs { get; set; } = "-install -silent";
    }

    public class DriversConfig
    {
        [JsonPropertyName("sdio_executables")]
        public List<string> SdioExecutables { get; set; } = new();

        [JsonPropertyName("driver_360_filename")]
        public string Driver360Filename { get; set; } = string.Empty;

        [JsonPropertyName("sdio_scan_args")]
        public string SdioScanArgs { get; set; } = "-nogui -verbose:31";

        [JsonPropertyName("sdio_install_args")]
        public string SdioInstallArgs { get; set; } = "-nogui -autoinstall -autoclose -verbose:31";

        [JsonPropertyName("sdio_single_install_arg")]
        public string SdioSingleInstallArg { get; set; } = "-install";

        [JsonPropertyName("driver_360_args")]
        public string Driver360Args { get; set; } = "-q";

        [JsonPropertyName("sdio_encoding")]
        public string SdioEncoding { get; set; } = "GBK";

        [JsonPropertyName("intel_6to12_gen")]
        public string Intel6To12Gen { get; set; } = "Intel_Graphics_6-12gen";

        [JsonPropertyName("intel_3to5_gen")]
        public string Intel3To5Gen { get; set; } = "Intel_Graphics_3-5gen";

        [JsonPropertyName("intel_6to12_gen_key")]
        public string Intel6To12GenKey { get; set; } = "6-12";

        [JsonPropertyName("intel_driver_name")]
        public string IntelDriverName { get; set; } = "Intel显卡驱动";
    }

    public class TimingConfig
    {
        [JsonPropertyName("update_check_delay_ms")]
        public int UpdateCheckDelayMs { get; set; } = 3000;

        [JsonPropertyName("progress_animation_interval_ms")]
        public int ProgressAnimationIntervalMs { get; set; } = 30;

        [JsonPropertyName("hardware_update_interval_ms")]
        public int HardwareUpdateIntervalMs { get; set; } = 1000;

        [JsonPropertyName("uptime_update_interval_seconds")]
        public int UptimeUpdateIntervalSeconds { get; set; } = 30;
    }

    public class InstallConfig
    {
        [JsonPropertyName("default_timeout_seconds")]
        public int DefaultTimeoutSeconds { get; set; } = 300;

        [JsonPropertyName("min_timeout_seconds")]
        public int MinTimeoutSeconds { get; set; } = 30;

        [JsonPropertyName("msapps_timeout_seconds")]
        public int MsAppsTimeoutSeconds { get; set; } = 120;
    }

    public class LogConfig
    {
        [JsonPropertyName("app_name")]
        public string AppName { get; set; } = "西林民高系统工具箱";

        [JsonPropertyName("max_entries")]
        public int MaxEntries { get; set; } = 1000;

        [JsonPropertyName("retained_entries")]
        public int RetainedEntries { get; set; } = 900;

        [JsonPropertyName("retention_days")]
        public int RetentionDays { get; set; } = 7;

        [JsonPropertyName("file_size_limit_mb")]
        public int FileSizeLimitMb { get; set; } = 10;

        [JsonPropertyName("retained_file_count")]
        public int RetainedFileCount { get; set; } = 10;

        [JsonPropertyName("cleanup_interval_hours")]
        public int CleanupIntervalHours { get; set; } = 1;
    }

    public class AppearanceConfig
    {
        [JsonPropertyName("theme")]
        public string Theme { get; set; } = "light";

        [JsonPropertyName("light_theme_file")]
        public string LightThemeFile { get; set; } = "Themes/QQNTTheme.xaml";

        [JsonPropertyName("dark_theme_file")]
        public string DarkThemeFile { get; set; } = "Themes/QQNTTheme.Dark.xaml";
    }
}

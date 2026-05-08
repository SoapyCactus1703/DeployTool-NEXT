using System.Collections.Generic;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class AppConfiguration
    {
        [YamlMember(Alias = "network")]
        public NetworkConfig Network { get; set; } = new();

        [YamlMember(Alias = "wps_activation")]
        public WpsActivationConfig WpsActivation { get; set; } = new();

        [YamlMember(Alias = "update")]
        public UpdateConfig Update { get; set; } = new();

        [YamlMember(Alias = "pawnio")]
        public PawnIOConfig PawnIO { get; set; } = new();

        [YamlMember(Alias = "drivers")]
        public DriversConfig Drivers { get; set; } = new();

        [YamlMember(Alias = "timing")]
        public TimingConfig Timing { get; set; } = new();

        [YamlMember(Alias = "install")]
        public InstallConfig Install { get; set; } = new();

        [YamlMember(Alias = "log")]
        public LogConfig Log { get; set; } = new();

        [YamlMember(Alias = "appearance")]
        public AppearanceConfig Appearance { get; set; } = new();
    }

    public class NetworkConfig
    {
        [YamlMember(Alias = "server_ip")]
        public string ServerIp { get; set; } = string.Empty;

        [YamlMember(Alias = "share_name")]
        public string ShareName { get; set; } = string.Empty;

        [YamlMember(Alias = "local_cache_path")]
        public string LocalCachePath { get; set; } = string.Empty;
    }

    public class WpsActivationConfig
    {
        [YamlMember(Alias = "activation_key")]
        public string ActivationKey { get; set; } = string.Empty;

        [YamlMember(Alias = "encrypted")]
        public bool Encrypted { get; set; }
    }

    public class UpdateConfig
    {
        [YamlMember(Alias = "gitee_repo")]
        public string GiteeRepo { get; set; } = string.Empty;

        [YamlMember(Alias = "api_base_url")]
        public string ApiBaseUrl { get; set; } = "https://gitee.com/api/v5";

        [YamlMember(Alias = "release_url_template")]
        public string ReleaseUrlTemplate { get; set; } = "https://gitee.com/{0}/releases";

        [YamlMember(Alias = "user_agent")]
        public string UserAgent { get; set; } = "SmartDeployTool-Updater";

        [YamlMember(Alias = "default_release_notes")]
        public string DefaultReleaseNotes { get; set; } = "暂无更新说明";

        [YamlMember(Alias = "check_delay_ms")]
        public int CheckDelayMs { get; set; } = 3000;

        [YamlMember(Alias = "http_timeout_minutes")]
        public int HttpTimeoutMinutes { get; set; } = 10;
    }

    public class PawnIOConfig
    {
        [YamlMember(Alias = "uninstall_paths")]
        public List<string> UninstallPaths { get; set; } = new();

        [YamlMember(Alias = "wait_ms")]
        public int WaitMs { get; set; } = 2000;

        [YamlMember(Alias = "short_wait_ms")]
        public int ShortWaitMs { get; set; } = 1000;

        [YamlMember(Alias = "max_retries")]
        public int MaxRetries { get; set; } = 3;

        [YamlMember(Alias = "install_args")]
        public string InstallArgs { get; set; } = "-install -silent";
    }

    public class DriversConfig
    {
        [YamlMember(Alias = "sdio_executables")]
        public List<string> SdioExecutables { get; set; } = new();

        [YamlMember(Alias = "driver_360_filename")]
        public string Driver360Filename { get; set; } = string.Empty;

        [YamlMember(Alias = "sdio_scan_args")]
        public string SdioScanArgs { get; set; } = "-nogui -verbose:31";

        [YamlMember(Alias = "sdio_install_args")]
        public string SdioInstallArgs { get; set; } = "-nogui -autoinstall -autoclose -verbose:31";

        [YamlMember(Alias = "sdio_single_install_arg")]
        public string SdioSingleInstallArg { get; set; } = "-install";

        [YamlMember(Alias = "driver_360_args")]
        public string Driver360Args { get; set; } = "-q";

        [YamlMember(Alias = "sdio_encoding")]
        public string SdioEncoding { get; set; } = "GBK";

        [YamlMember(Alias = "intel_6to12_gen")]
        public string Intel6To12Gen { get; set; } = "Intel_Graphics_6-12gen";

        [YamlMember(Alias = "intel_3to5_gen")]
        public string Intel3To5Gen { get; set; } = "Intel_Graphics_3-5gen";

        [YamlMember(Alias = "intel_6to12_gen_key")]
        public string Intel6To12GenKey { get; set; } = "6-12";

        [YamlMember(Alias = "intel_driver_name")]
        public string IntelDriverName { get; set; } = "Intel显卡驱动";
    }

    public class TimingConfig
    {
        [YamlMember(Alias = "update_check_delay_ms")]
        public int UpdateCheckDelayMs { get; set; } = 3000;

        [YamlMember(Alias = "progress_animation_interval_ms")]
        public int ProgressAnimationIntervalMs { get; set; } = 30;

        [YamlMember(Alias = "hardware_update_interval_ms")]
        public int HardwareUpdateIntervalMs { get; set; } = 1000;

        [YamlMember(Alias = "uptime_update_interval_seconds")]
        public int UptimeUpdateIntervalSeconds { get; set; } = 30;
    }

    public class InstallConfig
    {
        [YamlMember(Alias = "default_timeout_seconds")]
        public int DefaultTimeoutSeconds { get; set; } = 300;

        [YamlMember(Alias = "min_timeout_seconds")]
        public int MinTimeoutSeconds { get; set; } = 30;

        [YamlMember(Alias = "msapps_timeout_seconds")]
        public int MsAppsTimeoutSeconds { get; set; } = 120;
    }

    public class LogConfig
    {
        [YamlMember(Alias = "app_name")]
        public string AppName { get; set; } = "西林民高系统工具箱";

        [YamlMember(Alias = "max_entries")]
        public int MaxEntries { get; set; } = 1000;

        [YamlMember(Alias = "retained_entries")]
        public int RetainedEntries { get; set; } = 900;

        [YamlMember(Alias = "retention_days")]
        public int RetentionDays { get; set; } = 7;

        [YamlMember(Alias = "file_size_limit_mb")]
        public int FileSizeLimitMb { get; set; } = 10;

        [YamlMember(Alias = "retained_file_count")]
        public int RetainedFileCount { get; set; } = 10;

        [YamlMember(Alias = "cleanup_interval_hours")]
        public int CleanupIntervalHours { get; set; } = 1;
    }

    public class AppearanceConfig
    {
        [YamlMember(Alias = "theme")]
        public string Theme { get; set; } = "light";

        [YamlMember(Alias = "light_theme_file")]
        public string LightThemeFile { get; set; } = "Themes/QQNTTheme.xaml";

        [YamlMember(Alias = "dark_theme_file")]
        public string DarkThemeFile { get; set; } = "Themes/QQNTTheme.Dark.xaml";
    }
}

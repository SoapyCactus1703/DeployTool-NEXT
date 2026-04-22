using System.Collections.ObjectModel;

namespace SmartDeployTool.Models
{
    public enum DriverDeviceStatus
    {
        Running,
        NotInstalled,
        Problem,
        Stopped,
        Unknown
    }

    public enum DriverMatchType
    {
        None,
        NotInstalled,
        BetterMatch,
        CurrentIsBest
    }

    public class SdioDeviceInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public string HwidReg { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string ConfigFlags { get; set; } = string.Empty;
        public DriverDeviceStatus DeviceStatus { get; set; } = DriverDeviceStatus.Unknown;
        public DriverMatchType MatchType { get; set; } = DriverMatchType.None;
        public SdioDriverInfo? CurrentDriver { get; set; }
        public SdioDriverInfo? BetterDriver { get; set; }
        public bool IsSelected { get; set; } = true;

        public string StatusDisplayText => DeviceStatus switch
        {
            DriverDeviceStatus.Running => "运行正常",
            DriverDeviceStatus.NotInstalled => "未安装驱动",
            DriverDeviceStatus.Problem => "存在问题",
            DriverDeviceStatus.Stopped => "已停止",
            _ => "未知"
        };

        public string MatchTypeDisplayText => MatchType switch
        {
            DriverMatchType.NotInstalled => "需要安装",
            DriverMatchType.BetterMatch => "有更新",
            DriverMatchType.CurrentIsBest => "已是最佳",
            _ => ""
        };

        public bool CanInstall => MatchType == DriverMatchType.NotInstalled || MatchType == DriverMatchType.BetterMatch;
    }

    public class SdioDriverInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Hwid { get; set; } = string.Empty;
        public string Inf { get; set; } = string.Empty;
        public string Score { get; set; } = string.Empty;
        public string Signat { get; set; } = string.Empty;
        public string PackName { get; set; } = string.Empty;
        public string DrvSection { get; set; } = string.Empty;
    }

    public class SdioScanResult
    {
        public ObservableCollection<SdioDeviceInfo> Devices { get; set; } = new();
        public int TotalDevices => Devices.Count;
        public int NotInstalledCount => Devices.Count(d => d.MatchType == DriverMatchType.NotInstalled);
        public int BetterMatchCount => Devices.Count(d => d.MatchType == DriverMatchType.BetterMatch);
        public int OkCount => Devices.Count(d => d.MatchType == DriverMatchType.CurrentIsBest);
        public bool HasInstallableDrivers => NotInstalledCount > 0 || BetterMatchCount > 0;
    }
}

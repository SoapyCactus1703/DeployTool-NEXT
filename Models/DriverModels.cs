using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 驱动设备状态枚举 - 表示设备的驱动安装状态
    /// </summary>
    public enum DriverDeviceStatus
    {
        /// <summary>正常运行</summary>
        Running,
        /// <summary>未安装驱动</summary>
        NotInstalled,
        /// <summary>存在问题</summary>
        Problem,
        /// <summary>已停止</summary>
        Stopped,
        /// <summary>未知状态</summary>
        Unknown
    }

    /// <summary>
    /// 驱动匹配类型枚举 - 表示驱动与设备的匹配程度
    /// </summary>
    public enum DriverMatchType
    {
        /// <summary>无匹配</summary>
        None,
        /// <summary>未安装（需要安装）</summary>
        NotInstalled,
        /// <summary>有更好的驱动</summary>
        BetterMatch,
        /// <summary>当前已是最佳</summary>
        CurrentIsBest
    }

    /// <summary>
    /// SDIO 设备信息 - 用于驱动安装页面的设备展示
    /// 支持属性变更通知以更新 UI
    /// </summary>
    public class SdioDeviceInfo : INotifyPropertyChanged
    {
        /// <summary>设备名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>设备状态描述</summary>
        public string Status { get; set; } = string.Empty;
        /// <summary>设备制造商</summary>
        public string Manufacturer { get; set; } = string.Empty;
        /// <summary>硬件 ID（注册表格式）</summary>
        public string HwidReg { get; set; } = string.Empty;
        /// <summary>设备类别</summary>
        public string Class { get; set; } = string.Empty;
        [System.Obsolete("未被业务逻辑使用，计划在未来版本移除")]
        public string ConfigFlags { get; set; } = string.Empty;
        /// <summary>设备状态（枚举）</summary>
        public DriverDeviceStatus DeviceStatus { get; set; } = DriverDeviceStatus.Unknown;
        /// <summary>驱动匹配类型</summary>
        public DriverMatchType MatchType { get; set; } = DriverMatchType.None;
        /// <summary>当前已安装的驱动</summary>
        public SdioDriverInfo? CurrentDriver { get; set; }
        /// <summary>可更新的更好驱动</summary>
        public SdioDriverInfo? BetterDriver { get; set; }

        private bool _isSelected = true;
        /// <summary>是否被选中安装（用于 UI 复选框）</summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>设备状态显示文本（中文）</summary>
        public string StatusDisplayText => DeviceStatus switch
        {
            DriverDeviceStatus.Running => "运行正常",
            DriverDeviceStatus.NotInstalled => "未安装驱动",
            DriverDeviceStatus.Problem => "存在问题",
            DriverDeviceStatus.Stopped => "已停止",
            _ => "未知"
        };

        /// <summary>匹配类型显示文本（中文）</summary>
        public string MatchTypeDisplayText => MatchType switch
        {
            DriverMatchType.NotInstalled => "需要安装",
            DriverMatchType.BetterMatch => "有更新",
            DriverMatchType.CurrentIsBest => "已是最佳",
            _ => ""
        };

        /// <summary>是否可以安装驱动（只读属性）</summary>
        public bool CanInstall => MatchType == DriverMatchType.NotInstalled || MatchType == DriverMatchType.BetterMatch;

        /// <summary>属性变更事件</summary>
        public event PropertyChangedEventHandler? PropertyChanged;
        /// <summary>触发属性变更通知</summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// SDIO 驱动信息 - 包含驱动的详细信息
    /// </summary>
    public class SdioDriverInfo
    {
        /// <summary>驱动名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>驱动提供商</summary>
        public string Provider { get; set; } = string.Empty;
        /// <summary>驱动日期</summary>
        public string Date { get; set; } = string.Empty;
        /// <summary>驱动版本</summary>
        public string Version { get; set; } = string.Empty;
        /// <summary>硬件 ID</summary>
        public string Hwid { get; set; } = string.Empty;
        /// <summary>INF 文件名</summary>
        public string Inf { get; set; } = string.Empty;
        [System.Obsolete("未被业务逻辑使用，计划在未来版本移除")]
        public string Score { get; set; } = string.Empty;
        [System.Obsolete("未被业务逻辑使用，计划在未来版本移除")]
        public string Signat { get; set; } = string.Empty;
        [System.Obsolete("未被业务逻辑使用，计划在未来版本移除")]
        public string PackName { get; set; } = string.Empty;
        [System.Obsolete("未被业务逻辑使用，计划在未来版本移除")]
        public string DrvSection { get; set; } = string.Empty;
    }

    /// <summary>
    /// SDIO 扫描结果 - 包含所有检测到的设备和驱动信息
    /// </summary>
    public class SdioScanResult
    {
        /// <summary>所有设备列表（ObservableCollection 支持 UI 自动更新）</summary>
        public ObservableCollection<SdioDeviceInfo> Devices { get; set; } = new();
        /// <summary>设备总数（只读计算属性）</summary>
        public int TotalDevices => Devices.Count;
        /// <summary>未安装驱动的设备数量（只读计算属性）</summary>
        public int NotInstalledCount => Devices.Count(d => d.MatchType == DriverMatchType.NotInstalled);
        /// <summary>有更好驱动的设备数量（只读计算属性）</summary>
        public int BetterMatchCount => Devices.Count(d => d.MatchType == DriverMatchType.BetterMatch);
        /// <summary>驱动已最佳的设备数量（只读计算属性）</summary>
        public int OkCount => Devices.Count(d => d.MatchType == DriverMatchType.CurrentIsBest);
        /// <summary>是否有可安装的驱动（只读计算属性）</summary>
        public bool HasInstallableDrivers => NotInstalledCount > 0 || BetterMatchCount > 0;
    }
}

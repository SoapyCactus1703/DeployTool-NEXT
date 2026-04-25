namespace SmartDeployTool.Models
{
    /// <summary>
    /// Intel 驱动支持信息 - 用于判断 CPU 是否支持 Intel 驱动自动检测
    /// </summary>
    public class IntelDriverSupport
    {
        /// <summary>CPU 名称</summary>
        public string CpuName { get; set; } = string.Empty;
        /// <summary>是否为 Intel CPU</summary>
        public bool IsIntel { get; set; }
        /// <summary>CPU 代数（如 8 表示第 8 代）</summary>
        public int Generation { get; set; }
        /// <summary>支持状态</summary>
        public IntelDriverStatus SupportStatus { get; set; }
        /// <summary>状态消息（中文说明）</summary>
        public string StatusMessage { get; set; } = string.Empty;
        /// <summary>推荐的驱动版本</summary>
        public string RecommendedDriver { get; set; } = string.Empty;
        /// <summary>是否可以安装驱动（只读属性）</summary>
        public bool CanInstall => SupportStatus == IntelDriverStatus.Supported;
    }

    /// <summary>
    /// Intel 驱动支持状态枚举
    /// </summary>
    public enum IntelDriverStatus
    {
        /// <summary>支持（在检测范围内）</summary>
        Supported,
        /// <summary>非 Intel CPU</summary>
        NotIntel,
        /// <summary>超出支持范围（代数过低或过高）</summary>
        OutOfRange,
        /// <summary>未知状态</summary>
        Unknown
    }
}

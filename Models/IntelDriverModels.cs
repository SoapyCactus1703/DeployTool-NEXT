namespace SmartDeployTool.Models
{
    public class IntelDriverSupport
    {
        public string CpuName { get; set; } = string.Empty;
        public bool IsIntel { get; set; }
        public int Generation { get; set; }
        public IntelDriverStatus SupportStatus { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string RecommendedDriver { get; set; } = string.Empty;
        public bool CanInstall => SupportStatus == IntelDriverStatus.Supported;
    }

    public enum IntelDriverStatus
    {
        Supported,
        NotIntel,
        OutOfRange,
        Unknown
    }
}

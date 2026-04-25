namespace SmartDeployTool.Models
{
    /// <summary>
    /// PawnIO 驱动安装结果枚举
    /// PawnIO 是用于底层硬件访问的驱动库
    /// </summary>
    public enum PawnIOInstallResult
    {
        /// <summary>安装成功</summary>
        Success,
        /// <summary>驱动已安装（无需重复安装）</summary>
        AlreadyInstalled,
        /// <summary>未找到安装程序</summary>
        SetupNotFound,
        /// <summary>安装失败</summary>
        InstallFailed
    }
}

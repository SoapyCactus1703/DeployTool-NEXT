using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 软件配置 - 定义软件安装的详细参数
    /// 从 Data/Config/软件库.json 中读取
    /// </summary>
    public class SoftwareConfig
    {
        /// <summary>软件名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>静默安装参数</summary>
        [JsonPropertyName("silent_args")]
        public string SilentArgs { get; set; } = string.Empty;

        /// <summary>安装器类型（nsis/inno/msi 等）</summary>
        [JsonPropertyName("installer_type")]
        public string InstallerType { get; set; } = string.Empty;

        /// <summary>命令前缀（如使用特定程序运行）</summary>
        [JsonPropertyName("command_prefix")]
        public string CommandPrefix { get; set; } = string.Empty;

        /// <summary>是否等待进程退出</summary>
        [JsonPropertyName("wait_for_exit")]
        public bool WaitForExit { get; set; } = true;

        /// <summary>超时时间（秒）</summary>
        [JsonPropertyName("timeout_seconds")]
        public int TimeoutSeconds { get; set; } = 300;

        /// <summary>INF 文件名（用于驱动安装）</summary>
        [JsonPropertyName("inf_file")]
        public string InfFile { get; set; } = string.Empty;
    }
}

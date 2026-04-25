using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 最终步骤配置 - 定义部署完成后的收尾工作
    /// 包括激活、驱动安装、系统优化等
    /// </summary>
    public class FinalStepsConfig
    {
        /// <summary>激活配置</summary>
        [JsonPropertyName("activation")]
        public ActivationItem? Activation { get; set; }

        /// <summary>驱动安装配置</summary>
        [JsonPropertyName("driver")]
        public DriverStepConfig? Driver { get; set; }

        /// <summary>.NET Framework 安装配置</summary>
        [JsonPropertyName("dotnet")]
        public DotnetItem? Dotnet { get; set; }

        /// <summary>右键菜单优化配置</summary>
        [JsonPropertyName("context_menu_optimize")]
        public ContextMenuOptimizeItem? ContextMenuOptimize { get; set; }

        /// <summary>时间同步配置</summary>
        [JsonPropertyName("time_sync")]
        public TimeSyncItem? TimeSync { get; set; }

        /// <summary>安全软件配置</summary>
        [JsonPropertyName("security")]
        public SecurityItem? Security { get; set; }
    }

    /// <summary>
    /// 激活项目配置
    /// </summary>
    public class ActivationItem : CategorizedDeployItemBase
    {
        /// <summary>激活说明备注</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// 驱动步骤配置 - 支持 Intel 驱动自动检测
    /// </summary>
    public class DriverStepConfig
    {
        /// <summary>Intel 自动检测配置</summary>
        [JsonPropertyName("intel_auto_detect")]
        public IntelAutoDetectStep? IntelAutoDetect { get; set; }

        /// <summary>执行顺序</summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }

        /// <summary>备注说明</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// Intel 驱动选项 - 根据 CPU 代数匹配
    /// </summary>
    public class IntelDriverOption : CategorizedDeployItemBase
    {
        /// <summary>CPU 代数范围（如 [8,9,10] 表示 8-10 代）</summary>
        public int[] CpuGenerationRange { get; set; } = Array.Empty<int>();
    }

    /// <summary>
    /// Intel 自动检测步骤配置
    /// </summary>
    public class IntelAutoDetectStep
    {
        /// <summary>是否启用自动检测</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>检测方式（如"SDIO"）</summary>
        [JsonPropertyName("detection_method")]
        public string DetectionMethod { get; set; } = string.Empty;

        /// <summary>前置条件（如需要先安装.NET）</summary>
        [JsonPropertyName("prerequisite")]
        public PrerequisiteItem? Prerequisite { get; set; }

        /// <summary>驱动选项列表（按 CPU 代数匹配）</summary>
        [JsonPropertyName("options")]
        public List<IntelDriverOption> Options { get; set; } = new();

        /// <summary>降级方案（检测失败时使用）</summary>
        [JsonPropertyName("fallback")]
        public string Fallback { get; set; } = string.Empty;
    }

    /// <summary>
    /// 前置条件项目
    /// </summary>
    public class PrerequisiteItem : CategorizedDeployItemBase
    {
    }

    /// <summary>
    /// 右键菜单优化项目
    /// </summary>
    public class ContextMenuOptimizeItem : CategorizedDeployItemBase
    {
        /// <summary>是否启用</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>备注说明</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// 安全软件项目（继承自可选项基类）
    /// </summary>
    public class SecurityItem : OptionalItemBase
    {
        /// <summary>备注说明</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// .NET Framework 安装项目
    /// </summary>
    public class DotnetItem : CategorizedDeployItemBase
    {
        /// <summary>备注说明</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// 时间同步项目
    /// </summary>
    public class TimeSyncItem : CategorizedDeployItemBase
    {
        /// <summary>是否启用</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>备注说明</summary>
        [JsonPropertyName("note")]
        public string Note { get; set; } = string.Empty;
    }
}

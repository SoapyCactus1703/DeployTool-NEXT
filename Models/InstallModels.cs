namespace SmartDeployTool.Models
{
    /// <summary>
    /// 安装状态枚举 - 表示软件安装的当前状态
    /// </summary>
    public enum InstallStatus
    {
        /// <summary>等待中</summary>
        Pending = 0,
        /// <summary>正在运行</summary>
        Running = 1,
        /// <summary>安装成功</summary>
        Success = 2,
        /// <summary>安装失败</summary>
        Failed = 3,
        /// <summary>安装超时</summary>
        Timeout = 4,
        /// <summary>已取消</summary>
        Cancelled = 5,
        /// <summary>已跳过</summary>
        Skipped = 6,
        /// <summary>需要手动处理（如压缩包）</summary>
        ManualRequired = 7
    }

    /// <summary>
    /// 安装结果 - 记录单个软件安装的最终结果
    /// </summary>
    public class InstallResult
    {
        /// <summary>软件名称</summary>
        public string SoftwareName { get; set; } = string.Empty;
        /// <summary>安装文件名</summary>
        public string FileName { get; set; } = string.Empty;
        /// <summary>安装状态</summary>
        public InstallStatus Status { get; set; }
        /// <summary>进程退出码</summary>
        public int ExitCode { get; set; }
        /// <summary>结果消息（成功/失败原因）</summary>
        public string Message { get; set; } = string.Empty;
        /// <summary>开始时间</summary>
        public DateTime StartTime { get; set; }
        /// <summary>结束时间</summary>
        public DateTime EndTime { get; set; }
        /// <summary>安装耗时</summary>
        public TimeSpan Duration => EndTime >= StartTime ? EndTime - StartTime : TimeSpan.Zero;
        /// <summary>是否成功</summary>
        public bool IsSuccess => Status == InstallStatus.Success;
        /// <summary>是否需要重启（退出码 3010）</summary>
        public bool RequiresRestart => ExitCode == 3010;
        /// <summary>是否为压缩包</summary>
        public bool IsArchive => !string.IsNullOrEmpty(ArchiveType);
        /// <summary>压缩包类型（zip/rar/7z 等）</summary>
        public string ArchiveType { get; set; } = string.Empty;
        /// <summary>解压后的路径</summary>
        public string ExtractedPath { get; set; } = string.Empty;
    }

    /// <summary>
    /// 安装进度 - 实时反映当前安装的进度信息
    /// </summary>
    public class InstallProgress
    {
        /// <summary>当前安装的软件名称</summary>
        public string CurrentSoftware { get; set; } = string.Empty;
        /// <summary>当前是第几个软件</summary>
        public int CurrentIndex { get; set; }
        /// <summary>总共需要安装多少个软件</summary>
        public int TotalCount { get; set; }
        /// <summary>进度百分比（自动计算）</summary>
        public double ProgressPercent => TotalCount > 0 ? Math.Min((double)CurrentIndex / TotalCount * 100, 100) : 0;
        /// <summary>当前安装状态</summary>
        public InstallStatus CurrentStatus { get; set; }
        /// <summary>状态描述信息（UI 展示用）</summary>
        public string StatusMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// 部署结果 - 记录整个部署方案的执行结果
    /// 包含所有软件安装的结果统计和详细信息
    /// </summary>
    public class DeploymentResult
    {
        /// <summary>部署方案名称</summary>
        public string PlanName { get; set; } = string.Empty;
        /// <summary>开始时间</summary>
        public DateTime StartTime { get; set; }
        /// <summary>结束时间</summary>
        public DateTime EndTime { get; set; }
        /// <summary>总耗时</summary>
        public TimeSpan TotalDuration => EndTime >= StartTime ? EndTime - StartTime : TimeSpan.Zero;
        /// <summary>所有安装结果列表</summary>
        public List<InstallResult> Results { get; set; } = new();
        /// <summary>成功数量（只读属性）</summary>
        public int SuccessCount => Results.Count(r => r.IsSuccess);
        /// <summary>失败数量（只读属性）</summary>
        public int FailedCount => Results.Count(r => r.Status == InstallStatus.Failed);
        /// <summary>跳过数量（只读属性）</summary>
        public int SkippedCount => Results.Count(r => r.Status == InstallStatus.Skipped);
        /// <summary>需要手动处理数量（只读属性）</summary>
        public int ManualRequiredCount => Results.Count(r => r.Status == InstallStatus.ManualRequired);
        /// <summary>是否全部成功（只读属性）</summary>
        public bool AllSuccess => FailedCount == 0 && ManualRequiredCount == 0;
        /// <summary>是否需要重启（只读属性）</summary>
        public bool RequiresRestart => Results.Any(r => r.RequiresRestart);

        /// <summary>获取所有失败的项目</summary>
        public List<InstallResult> FailedItems => Results
            .Where(r => r.Status == InstallStatus.Failed)
            .ToList();

        /// <summary>获取所有跳过的项目</summary>
        public List<InstallResult> SkippedItems => Results
            .Where(r => r.Status == InstallStatus.Skipped)
            .ToList();

        /// <summary>获取所有需要手动处理的项目</summary>
        public List<InstallResult> ManualRequiredItems => Results
            .Where(r => r.Status == InstallStatus.ManualRequired)
            .ToList();

        /// <summary>获取需要手动解压的压缩包列表</summary>
        public List<ArchiveItem> ArchivesRequiringManualAction => Results
            .Where(r => r.IsArchive && r.Status == InstallStatus.ManualRequired)
            .Select(r => new ArchiveItem
            {
                Name = r.SoftwareName,
                FileName = r.FileName,
                ArchiveType = r.ArchiveType,
                Message = r.Message
            })
            .ToList();

        /// <summary>获取部署摘要报告</summary>
        public DeploymentSummary GetSummary()
        {
            return new DeploymentSummary
            {
                PlanName = PlanName,
                TotalDuration = TotalDuration,
                TotalItems = Results.Count,
                SuccessCount = SuccessCount,
                FailedCount = FailedCount,
                SkippedCount = SkippedCount,
                ManualRequiredCount = ManualRequiredCount,
                FailedItems = FailedItems.Select(r => r.SoftwareName).ToList(),
                SkippedItems = SkippedItems.Select(r => r.SoftwareName).ToList(),
                ArchivesRequiringManualAction = ArchivesRequiringManualAction,
                RequiresRestart = RequiresRestart
            };
        }
    }

    /// <summary>
    /// 部署摘要 - 用于生成部署报告的汇总信息
    /// </summary>
    public class DeploymentSummary
    {
        /// <summary>方案名称</summary>
        public string PlanName { get; set; } = string.Empty;
        /// <summary>总耗时</summary>
        public TimeSpan TotalDuration { get; set; }
        /// <summary>总项目数</summary>
        public int TotalItems { get; set; }
        /// <summary>成功数量</summary>
        public int SuccessCount { get; set; }
        /// <summary>失败数量</summary>
        public int FailedCount { get; set; }
        /// <summary>跳过数量</summary>
        public int SkippedCount { get; set; }
        /// <summary>需要手动处理数量</summary>
        public int ManualRequiredCount { get; set; }
        /// <summary>失败项目名称列表</summary>
        public List<string> FailedItems { get; set; } = new();
        /// <summary>跳过项目名称列表</summary>
        public List<string> SkippedItems { get; set; } = new();
        /// <summary>需要手动解压的压缩包列表</summary>
        public List<ArchiveItem> ArchivesRequiringManualAction { get; set; } = new();
        /// <summary>是否需要重启</summary>
        public bool RequiresRestart { get; set; }

        /// <summary>生成格式化的文本报告</summary>
        public override string ToString()
        {
            var lines = new List<string>
            {
                $"========== 部署报告 ==========",
                $"方案: {PlanName}",
                $"总耗时: {TotalDuration:hh\\:mm\\:ss}",
                $"总计: {TotalItems} 项",
                $"成功: {SuccessCount} 项",
                $"失败: {FailedCount} 项",
                $"跳过: {SkippedCount} 项",
                $"需手动处理: {ManualRequiredCount} 项"
            };

            if (FailedItems.Any())
            {
                lines.Add("");
                lines.Add("--- 失败项目 ---");
                lines.AddRange(FailedItems);
            }

            if (SkippedItems.Any())
            {
                lines.Add("");
                lines.Add("--- 跳过项目 ---");
                lines.AddRange(SkippedItems);
            }

            if (ArchivesRequiringManualAction.Any())
            {
                lines.Add("");
                lines.Add("--- 需手动解压运行的压缩包 ---");
                foreach (var archive in ArchivesRequiringManualAction)
                {
                    lines.Add($"[{archive.ArchiveType}] {archive.FileName} - {archive.Name}");
                }
            }

            if (RequiresRestart)
            {
                lines.Add("");
                lines.Add("注意: 部分软件安装后需要重启计算机");
            }

            lines.Add("================================");
            return string.Join(Environment.NewLine, lines);
        }
    }

    /// <summary>
    /// 压缩包项目信息
    /// </summary>
    public class ArchiveItem
    {
        /// <summary>软件名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>文件名</summary>
        public string FileName { get; set; } = string.Empty;
        /// <summary>压缩包类型</summary>
        public string ArchiveType { get; set; } = string.Empty;
        /// <summary>状态消息</summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// 软件信息 - 用于安装执行时的软件配置
    /// 从部署方案和软件库配置合并生成
    /// </summary>
    public class SoftwareInfo
    {
        /// <summary>软件名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>软件分类</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>安装文件名</summary>
        public string File { get; set; } = string.Empty;
        /// <summary>静默安装参数</summary>
        public string SilentArgs { get; set; } = string.Empty;
        /// <summary>安装器类型（nsis/inno/msi 等）</summary>
        public string InstallerType { get; set; } = string.Empty;
        /// <summary>命令前缀（如使用特定程序运行）</summary>
        public string CommandPrefix { get; set; } = string.Empty;
        /// <summary>是否等待进程退出</summary>
        public bool WaitForExit { get; set; } = true;
        /// <summary>超时时间（秒）</summary>
        public int TimeoutSeconds { get; set; } = 300;
        /// <summary>安装顺序</summary>
        public int Order { get; set; }
        /// <summary>是否为压缩包</summary>
        public bool IsArchive { get; set; }
        /// <summary>压缩包类型</summary>
        public string ArchiveType { get; set; } = string.Empty;
        /// <summary>是否需要激活</summary>
        public bool RequiresActivation { get; set; }
        /// <summary>INF 文件名（驱动安装用）</summary>
        public string InfFile { get; set; } = string.Empty;
    }

    /// <summary>
    /// CPU 信息
    /// </summary>
    public class CpuInfo
    {
        /// <summary>CPU 名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>CPU 代数（Intel）</summary>
        public int Generation { get; set; }
        /// <summary>制造商（Intel/AMD）</summary>
        public string Manufacturer { get; set; } = string.Empty;
    }
}

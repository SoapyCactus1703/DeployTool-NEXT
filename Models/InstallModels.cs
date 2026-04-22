namespace SmartDeployTool.Models
{
    public enum InstallStatus
    {
        Pending = 0,
        Running = 1,
        Success = 2,
        Failed = 3,
        Timeout = 4,
        Cancelled = 5,
        Skipped = 6,
        ManualRequired = 7
    }

    public class InstallResult
    {
        public string SoftwareName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public InstallStatus Status { get; set; }
        public int ExitCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration => EndTime - StartTime;
        public bool IsSuccess => Status == InstallStatus.Success;
        public bool RequiresRestart => ExitCode == 3010;
        public bool IsArchive => !string.IsNullOrEmpty(ArchiveType);
        public string ArchiveType { get; set; } = string.Empty;
        public string ExtractedPath { get; set; } = string.Empty;
    }

    public class InstallProgress
    {
        public string CurrentSoftware { get; set; } = string.Empty;
        public int CurrentIndex { get; set; }
        public int TotalCount { get; set; }
        public double ProgressPercent => TotalCount > 0 ? (double)CurrentIndex / TotalCount * 100 : 0;
        public InstallStatus CurrentStatus { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }

    public class DeploymentResult
    {
        public string PlanName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan TotalDuration => EndTime - StartTime;
        public List<InstallResult> Results { get; set; } = new();
        public int SuccessCount => Results.Count(r => r.IsSuccess);
        public int FailedCount => Results.Count(r => r.Status == InstallStatus.Failed);
        public int SkippedCount => Results.Count(r => r.Status == InstallStatus.Skipped);
        public int ManualRequiredCount => Results.Count(r => r.Status == InstallStatus.ManualRequired);
        public bool AllSuccess => FailedCount == 0 && ManualRequiredCount == 0;
        public bool RequiresRestart => Results.Any(r => r.RequiresRestart);

        public List<InstallResult> FailedItems => Results
            .Where(r => r.Status == InstallStatus.Failed)
            .ToList();

        public List<InstallResult> SkippedItems => Results
            .Where(r => r.Status == InstallStatus.Skipped)
            .ToList();

        public List<InstallResult> ManualRequiredItems => Results
            .Where(r => r.Status == InstallStatus.ManualRequired)
            .ToList();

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

    public class DeploymentSummary
    {
        public string PlanName { get; set; } = string.Empty;
        public TimeSpan TotalDuration { get; set; }
        public int TotalItems { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public int SkippedCount { get; set; }
        public int ManualRequiredCount { get; set; }
        public List<string> FailedItems { get; set; } = new();
        public List<string> SkippedItems { get; set; } = new();
        public List<ArchiveItem> ArchivesRequiringManualAction { get; set; } = new();
        public bool RequiresRestart { get; set; }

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

    public class ArchiveItem
    {
        public string Name { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ArchiveType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class SoftwareInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public string SilentArgs { get; set; } = string.Empty;
        public string InstallerType { get; set; } = string.Empty;
        public string CommandPrefix { get; set; } = string.Empty;
        public bool WaitForExit { get; set; } = true;
        public int TimeoutSeconds { get; set; } = 300;
        public int Order { get; set; }
        public bool IsArchive { get; set; }
        public string ArchiveType { get; set; } = string.Empty;
        public bool RequiresActivation { get; set; }
        public string InfFile { get; set; } = string.Empty;
    }

    public class CpuInfo
    {
        public string Name { get; set; } = string.Empty;
        public int Generation { get; set; }
        public string Manufacturer { get; set; } = string.Empty;
    }
}

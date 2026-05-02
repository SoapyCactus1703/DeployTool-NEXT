# 西林民高系统工具箱 - 项目 Bug 分析报告

> **版本**: v16.0.2 | **分析日期**: 2026-05-01 | **修订**: 去伪存真版

---

## 真实 Bug

### Bug #1 - 高危：InstallExecutor 取消部署时安装进程未终止

**文件**: [InstallExecutor.cs](file:///x:/DeployTool/Services/InstallExecutor.cs#L330-L383)

**位置**: `ExecuteProcessAsync` 方法

**问题描述**:
```csharp
private async Task<InstallResult> ExecuteProcessAsync(SoftwareInfo item, ProcessStartInfo startInfo, ...)
{
    using var process = new Process { StartInfo = startInfo };
    process.Start();
    // ⚠ 没有注册取消回调
    var completed = await Task.Run(() => process.WaitForExit((int)timeout.TotalMilliseconds), ct);
    ...
}
```

当用户取消部署时：
1. `Task.Run(() => process.WaitForExit(...), ct)` 因 CancellationToken 取消而抛出 `OperationCanceledException`
2. 但安装进程（如 Chrome 安装程序）继续在后台运行
3. 用户看到"已取消"提示，实际安装仍在进行
4. 后续部署项被跳过，但当前项的安装进程可能继续修改系统状态

**影响范围**: 所有安装类型（`InstallSoftwareAsync`、`InstallMsAppAsync`、`ExecuteBatchScriptAsync`、`InstallInfDriverAsync`）都通过 `ExecuteProcessAsync` 执行，全部受影响。

**修复方案**:
```csharp
process.Start();
ct.Register(() =>
{
    try { if (!process.HasExited) process.Kill(); } catch { }
});
var completed = await Task.Run(() => process.WaitForExit((int)timeout.TotalMilliseconds), ct);
```

或在 catch `OperationCanceledException` 中手动终止进程：
```csharp
catch (OperationCanceledException)
{
    try { if (!process.HasExited) process.Kill(); } catch { }
    result.Status = InstallStatus.Cancelled;
    result.Message = $"{failPrefix}已取消";
}
```

---

### Bug #2 - 中危：DeploymentProgressViewModel.AddLog 日志截断触发大量 UI 刷新

**文件**: [DeploymentProgressViewModel.cs](file:///x:/DeployTool/ViewModels/DeploymentProgressViewModel.cs#L227-L240)

**问题描述**:
```csharp
public void AddLog(string message)
{
    Logs.Add(message);
    if (Logs.Count > 500)
    {
        var keepItems = Logs.Skip(Logs.Count - 400).ToList();
        Logs.Clear();                         // 触发 Reset 通知
        foreach (var item in keepItems)
        {
            Logs.Add(item);                   // 触发 400 次 Add 通知！
        }
    }
}
```

部署大量软件时日志轻松超过 500 条。清空后重新添加 400 条日志，触发 400 次 `CollectionChanged(Add)` 事件，导致 WPF ListView 进行 400 次项插入操作，造成可见的界面卡顿。

**修复方案**: 使用 `AddRange` 扩展方法（仅触发一次 Reset 通知），或使用虚拟化列表仅渲染可见区域。

---

### Bug #3 - 低危：InstallExecutor._disposed 未声明 volatile

**文件**: [InstallExecutor.cs](file:///x:/DeployTool/Services/InstallExecutor.cs#L584-L594)

**问题描述**:
```csharp
public void Dispose()
{
    if (_disposed) return;        // ← _disposed 未 volatile
    lock (_ctsLock) { ... }
    _disposed = true;             // ← 写入在锁外
}
```

`_disposed` 字段没有被 `volatile` 声明。虽然当前 Dispose 只在应用退出时由 DI 容器调用一次，实际不会出问题，但代码语义上不够严谨。

**修复方案**: `private volatile bool _disposed;`

---

## 设计选择说明（非 Bug）

以下项目在初版中被标记为 Bug，但经重新审视，它们是合理的设计选择或仅在理论/极端场景下才存在的问题：

### D#1 - ProcessHelper.RunWithOutputAsync 的"死锁"

**初版判定**: 高危死锁

**实际情况**: 代码先启动了 `ReadToEndAsync`（stdout 和 stderr），再调用 `WaitForExitAsync`。两个异步读取任务在 WaitForExitAsync 之前就已并发运行，持续消费管道数据。进程不会因管道缓冲区满而阻塞，因为异步读取器一直在消费。这是 .NET 官方推荐的异步读取模式，不存在死锁。

### D#2 - UseShellExecute = true + Verb = "runas"

**初版判定**: 高危进程管理问题

**实际情况**: .NET 中 `ProcessStartInfo.Verb` 只有在 `UseShellExecute = true` 时才生效。代码使用 `Verb = "runas"` 来获取 UAC 提权，这是从非管理员应用启动管理员进程的标准方式。替代方案（如整个应用以管理员运行）体验更差。

### D#3 - HardwareMonitorService 单一 _dataLock

**初版判定**: 中危锁粒度过粗

**实际情况**: 单锁设计简单且正确。传感器更新操作在亚毫秒级完成，UI 读取被阻塞的时间可忽略。`ReaderWriterLockSlim` 虽然更精细，但增加了代码复杂度，且自身有性能开销。对于学校部署工具，简洁性优先。

### D#4 - FindMatchingGpu 首单词匹配

**初版判定**: 中危多GPU数据错误

**实际情况**: 目标环境是学校机房电脑，通常只有一个 GPU（集成显卡或独立显卡）。首单词匹配在单 GPU 环境下完全正确。多 GPU 是极端边缘场景。

### D#5 - SdioService GBK 编码

**初版判定**: 中危编码异常

**实际情况**: 目标环境是中文 Windows 系统，GBK 编码始终可用。在目标环境下不会出现任何问题。

### D#6 - SettingsService.AppSettings 空壳

**初版判定**: 中危设置无法持久化

**实际情况**: 这是未完成的功能占位，不是 Bug。应用当前通过 `AppConfigProvider` 管理配置，`SettingsService` 是为将来扩展预留的。功能缺失不等于 Bug。

### D#7 - ThemeService.SaveTheme 可能丢失配置

**初版判定**: 中危配置数据丢失

**实际情况**: 当前 `appsettings.json` 的 `appearance` 段只有 `theme` 一个字段，不存在丢失问题。实现精确匹配了当前数据结构。

### D#8 - AsyncRelayCommand<T>._pendingParameter 竞态

**初版判定**: 低危参数竞态

**实际情况**: WPF 的 `CanExecute` 和 `Execute` 都在 UI 线程上调用，不存在并发访问 `_pendingParameter` 的可能。

### D#9 - process.Kill() 未指定 entireProcessTree

**初版判定**: 低危子进程残留

**实际情况**: 安装程序可能启动浏览器等无关进程（如"查看新功能"页面），`Kill(entireProcessTree: true)` 会把这些无关进程也杀掉。只杀主进程是更安全的策略。

---

## Bug 汇总表

| 编号 | 严重程度 | 文件 | 问题类别 | 修复难度 |
|------|---------|------|----------|----------|
| Bug#1 | **高危** | InstallExecutor.cs | 取消不杀进程 | 低 |
| Bug#2 | **中危** | DeploymentProgressViewModel.cs | 日志截断卡顿 | 低 |
| Bug#3 | **低危** | InstallExecutor.cs | volatile 缺失 | 低 |

---

## 修订记录

| 版本 | 变更 |
|------|------|
| v1 (初版) | 10 个 Bug（2 高危、3 中危、5 低危） |
| v2 (深度审查版) | 16 个 Bug（3 高危、8 中危、5 低危） |
| **v3 (去伪存真版)** | **3 个真实 Bug（1 高危、1 中危、1 低危）+ 9 项设计选择说明** |

**v2→v3 主要变更**:
- 移除 ProcessHelper "死锁"（异步读取模式正确，不会死锁）
- 移除 UseShellExecute 提权问题（标准 UAC 提权方式）
- 移除锁粒度问题（简洁性优先的合理权衡）
- 移除 FindMatchingGpu 匹配问题（目标环境单 GPU）
- 移除 GBK 编码问题（目标环境中文 Windows）
- 移除 SettingsService 空壳（未完成功能 ≠ Bug）
- 移除 ThemeService 数据丢失（当前结构无丢失风险）
- 移除 AsyncRelayCommand 竞态（WPF 单线程命令执行）
- 移除 Kill 进程树问题（有意避免杀无关进程）

---

*文档生成日期: 2026-05-01 | 修订日期: 2026-05-01 | 基于项目 v16.0.2 代码审查*

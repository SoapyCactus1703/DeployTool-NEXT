# SmartDeployTool Bug 分析报告

> 审查日期: 2026-04-25
> 审查范围: 全项目代码

---

## 一、严重 Bug（需立即修复）

### BUG-001: CustomDeploymentDialog 重复事件订阅导致 UpdateSelectedCount 被调用两次

**位置**: [CustomDeploymentDialog.xaml.cs:47-52](file:///G:/DeployTool/Views/CustomDeploymentDialog.xaml.cs#L47) + [CustomDeploymentViewModel.cs:73-78](file:///G:/DeployTool/ViewModels/CustomDeploymentViewModel.cs#L73)

**描述**: ViewModel 构造函数中已经为 `CommonSoftware`、`MsApps`、`Scripts` 的每一项订阅了 `PropertyChanged` 事件来调用 `UpdateSelectedCount()`。View code-behind 中又重复订阅了相同的事件，导致每次属性变更时 `UpdateSelectedCount()` 被调用两次。

**影响**: 计数可能不准确，UI 不必要的双重刷新。

**修复**: 移除 View code-behind 中的重复订阅，仅保留 ViewModel 中的订阅。

---

### BUG-002: PawnIO 卸载路径硬编码，无法覆盖 x86 安装

**位置**: [SettingsPage.xaml.cs:26](file:///G:/DeployTool/Views/SettingsPage.xaml.cs#L26) / [SettingsWindow.xaml.cs:47](file:///G:/DeployTool/Views/SettingsWindow.xaml.cs#L47)

**描述**: 卸载路径硬编码为 `C:\Program Files\PawnIO\uninstall.exe`，如果 PawnIO 安装在 `Program Files (x86)` 目录下，卸载操作会因文件不存在而失败。

```csharp
var uninstallPath = @"C:\Program Files\PawnIO\uninstall.exe";
```

**影响**: 64位系统上 PawnIO 安装在 x86 目录时无法卸载。

**修复**: 同时检查 `Program Files` 和 `Program Files (x86)`，或使用注册表查询实际安装路径。

---

### BUG-003: SoftwareConfig.TimeoutSeconds 缺少范围验证

**位置**: [SoftwareConfig.cs](file:///G:/DeployTool/Models/SoftwareConfig.cs) + [InstallExecutor.cs:342](file:///G:/DeployTool/Services/InstallExecutor.cs#L342)

**描述**: `TimeoutSeconds` 属性没有范围限制，JSON 配置文件可设置为 0 或负数。当值为 0 时，`WaitForExit(0)` 立即返回 false，导致所有安装都被判定为超时；为负数时抛出 `ArgumentOutOfRangeException`。

**影响**: 配置错误会导致所有软件安装失败。

**修复**: 在 `InstallExecutor` 中添加最小值保护：
```csharp
var timeoutSeconds = Math.Max(item.TimeoutSeconds, 30);
var timeout = TimeSpan.FromSeconds(timeoutSeconds);
```

---

### BUG-004: UpdateWindow / SystemDetailWindow 的 ViewModel 未 Dispose

**位置**: [UpdateWindow.xaml.cs](file:///G:/DeployTool/Views/UpdateWindow.xaml.cs) / [DialogService.cs:155-164](file:///G:/DeployTool/Services/DialogService.cs#L155)

**描述**: 
- `UpdateWindow` 关闭时未调用 `_viewModel.Dispose()`，导致 `CancellationTokenSource` 未释放，事件未取消订阅
- `SystemDetailViewModel` 包含 `DispatcherTimer`，窗口关闭后 Timer 继续运行直到 GC 回收

**影响**: 资源泄漏，Timer 持续运行消耗 CPU。

**修复**: 在窗口的 `OnClosed` 中调用 `ViewModel.Dispose()`。

---

### BUG-005: ServerConnectionService 线程安全问题

**位置**: [ServerConnectionService.cs:65-73](file:///G:/DeployTool/Services/ServerConnectionService.cs#L65)

**描述**: `UpdateStatus` 方法在 `lock` 内更新 `_statusText` 和 `_statusColor`，但属性 getter 读取时没有加锁，可能读到不一致的状态。`_isConnected` 是 volatile 的，但 `_statusText` 和 `_statusColor` 不是。

**影响**: UI 可能短暂显示不一致的连接状态文本和颜色。

**修复**: 在属性 getter 中也加锁，或使用 `Interlocked` 操作。

---

### BUG-006: HardwareMonitorService.Update() 同步 WMI 查询阻塞线程池

**位置**: [MainViewModel.cs:419-427](file:///G:/DeployTool/ViewModels/MainViewModel.cs#L419)

**描述**: `_hardwareMonitor.Update()` 是同步 WMI 查询，在 `System.Timers.Timer` 的线程池线程上执行。WMI 查询可能耗时较长（首次查询或系统负载高时），会阻塞定时器线程。

```csharp
_hardwareMonitor.Update();  // 同步阻塞
await Application.Current.Dispatcher.InvokeAsync(() => { ... });
```

**影响**: 硬件监控数据更新延迟，线程池饥饿。

**修复**: 包装在 `Task.Run()` 中异步执行。

---

## 二、中等 Bug

### BUG-007: OptimizationViewModel 3秒轮询刷新系统状态

**位置**: [OptimizationViewModel.cs:183-191](file:///G:/DeployTool/ViewModels/OptimizationViewModel.cs#L183)

**描述**: 每 3 秒执行 4 个 WMI/注册表查询（电源计划、自动更新、休眠、UAC），这些设置极少变化，且页面不可见时也在运行。

**修复**: 间隔改为 30 秒，页面不可见时暂停。

---

### BUG-008: WpsActivationDialog 使用 MessageBox 而非 CustomDialogWindow

**位置**: [WpsActivationDialog.xaml.cs:155](file:///G:/DeployTool/Views/WpsActivationDialog.xaml.cs#L155)

**描述**: 复制失败时使用系统 `MessageBox.Show`，与项目其他地方的 `CustomDialogWindow` 风格不一致。

**修复**: 替换为 `CustomDialogWindow.ShowError()`。

---

### BUG-009: DeploymentProgressWindow 异常处理不完整

**位置**: [DeploymentProgressWindow.xaml.cs:44-54](file:///G:/DeployTool/Views/DeploymentProgressWindow.xaml.cs#L44)

**描述**: `Loaded` 事件中 catch 只记录日志，不更新 UI 状态。如果 `ExecuteDeploymentAsync` 抛出未预期异常，用户可能看到空白窗口，取消和退出按钮都不可见。

**修复**: catch 中也调用 `OnDeploymentCompleted` 或手动设置按钮可见性。

---

### BUG-010: SystemOptimizationService.RestartExplorerAsync 中 Process.Start 返回值未检查

**位置**: [SystemOptimizationService.cs:276](file:///G:/DeployTool/Services/SystemOptimizationService.cs#L276)

**描述**: `Process.Start` 可能返回 null，直接 using 会在 null 上调用 Dispose。

```csharp
using (Process.Start(new ProcessStartInfo { ... })) { }
```

**修复**: 添加 null 检查。

---

### BUG-011: DeploymentConfigService 同步加载配置影响启动速度

**位置**: [DeploymentConfigService.cs:78-79](file:///G:/DeployTool/Services/DeploymentConfigService.cs#L78)

**描述**: 构造函数中同步调用 `LoadConfigs()` 读取并解析 JSON 文件，作为 Singleton 在 DI 容器构建时执行，阻塞启动。

**修复**: 改为异步加载或延迟初始化。

---

### BUG-012: CustomDeploymentDialog 手动绑定事件而非使用 MVVM 双向绑定

**位置**: [CustomDeploymentDialog.xaml.cs:47-61](file:///G:/DeployTool/Views/CustomDeploymentDialog.xaml.cs#L47)

**描述**: 为每个 ComboBox 和 CheckBox 手动订阅事件同步 ViewModel 属性，违反 MVVM 模式，代码冗余且容易遗漏。

**修复**: 使用双向绑定 `{Binding Property, Mode=TwoWay}` 替代事件订阅。

---

## 三、低优先级 Bug

### BUG-013: AesEncryption Legacy Salt/IV 硬编码

**位置**: [AesEncryption.cs:93-94](file:///G:/DeployTool/Helpers/AesEncryption.cs#L93)

**描述**: Legacy 加密的 Salt 和 IV 硬编码在代码中，可被逆向工程获取。

---

### BUG-014: SdioService 中 360驱动大师和 SDIO 文件名硬编码版本号

**位置**: [SdioService.cs:100-101](file:///G:/DeployTool/Services/SdioService.cs#L100) / [SdioService.cs:162-166](file:///G:/DeployTool/Services/SdioService.cs#L162)

**描述**: 文件名包含版本号（如 `360驱动大师_2.0.0.2050_Single.exe`、`SDIO_x64_R829.exe`），版本更新时需要修改代码。

---

### BUG-015: AppConfiguration 默认 ServerIp 硬编码

**位置**: [AppConfiguration.cs:20](file:///G:/DeployTool/Models/AppConfiguration.cs#L20)

**描述**: 默认 IP `172.16.10.85` 硬编码在模型中，配置文件缺失时使用此值。

---

## 问题统计

| 严重级别 | 数量 |
|---------|------|
| 严重    | 6    |
| 中等    | 6    |
| 低      | 3    |
| **合计** | **15** |

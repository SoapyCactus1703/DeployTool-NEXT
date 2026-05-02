# DeployTool Rust 替换分析报告

## 项目概览

本项目为"西林民高系统工具箱"，基于 .NET 10 / WPF 的 Windows 桌面部署工具，集硬件实时监控、自动化流程部署、系统优化管理于一体。目标框架 `net10.0-windows`，发布为单文件自包含应用（win-x64）。

主要依赖：LibreHardwareMonitorLib、System.Management (WMI)、Microsoft.Extensions.DependencyInjection、Serilog。

---

## 评估标准

| 维度 | 说明 |
|------|------|
| 计算密集度 | CPU 密集型操作越多，Rust 收益越大 |
| I/O 密集度 | 文件/网络 I/O 越重，Rust 零拷贝优势越明显 |
| 系统交互深度 | P/Invoke 和底层 API 调用越多，Rust FFI 零开销越有优势 |
| 框架耦合度 | 与 WPF/UI 框架绑定越深，越不适合替换 |
| 生态依赖 | 依赖 C# 特有库（如 LibreHardwareMonitor）越重，替换成本越高 |

---

## 强烈推荐 Rust 重写（高收益）

### 1. AesEncryption.cs — 加密模块

| 属性 | 评估 |
|------|------|
| 计算密集度 | **高** — PBKDF2 100000 次迭代 + AES-256-GCM |
| 框架耦合度 | **低** — 纯计算逻辑，无 UI 依赖 |
| 替换难度 | **低** |
| 预期收益 | **2-5 倍性能提升** |

**推荐原因：**

- PBKDF2 100000 次迭代是 CPU 密集型操作，Rust 的 `ring` / `pbkdf2` crate 可充分利用 AES-NI 硬件加速
- AES-GCM 在 Rust 的 `aes-gcm` crate 中基于 `aesni` 实现，性能优于 .NET 的 `SHA256.Create()`（后者有对象分配和虚调用开销）
- 密钥材料安全清零：Rust 的 `Zeroize` trait 可保证密钥在作用域结束后被安全清零，比 C# 的 `CryptographicOperations.ZeroMemory` 更可靠
- Rust 可在栈上分配固定大小缓冲区（salt/nonce/tag），避免堆分配

**Rust crate 推荐：** `aes-gcm`、`pbkdf2`、`ring`、`zeroize`

---

### 2. UpdateService.cs — 更新服务

| 属性 | 评估 |
|------|------|
| 计算密集度 | **中** — SHA256 哈希校验 |
| I/O 密集度 | **高** — HTTP 流式下载 + ZIP 解压 + 文件写入 |
| 框架耦合度 | **低** — 可剥离为独立库 |
| 替换难度 | **中** |
| 预期收益 | **显著** |

**推荐原因：**

- SHA256 校验：Rust 的 `sha2` crate 性能优于 .NET 实现，无对象分配开销
- 流式下载：Rust 的 `reqwest` + `tokio::io::copy` 可实现零拷贝下载，缓冲区策略更灵活
- ZIP 解压：Rust 的 `zip` crate 可替代 `System.IO.Compression`
- 语义化版本解析：Rust 的零拷贝字符串解析更高效

**Rust crate 推荐：** `sha2`、`reqwest`、`tokio`、`zip`、`semver`

---

### 3. SdioLogParser.cs — 日志解析器

| 属性 | 评估 |
|------|------|
| 计算密集度 | **中低** — 文本解析 + 字符串匹配 |
| I/O 密集度 | **中** — GBK 编码日志文件读取 |
| 框架耦合度 | **低** — 纯解析逻辑 |
| 替换难度 | **低** |
| 预期收益 | **内存分配大幅减少** |

**推荐原因：**

- 典型文本解析场景，Rust 的零拷贝字符串切片（`&str`）可显著减少内存分配
- GBK 解码：Rust 的 `encoding_rs` crate 是 Mozilla 开发的高性能编码转换库
- 大日志文件场景下，Rust 的流式解析可避免 `File.ReadAllLines` 一次性加载全部内容
- `HashSet` 去重和排序逻辑在 Rust 中同样高效

**Rust crate 推荐：** `encoding_rs`、`nom`（可选，用于复杂解析）

---

## 值得考虑 Rust 重写（中等收益）

### 4. SystemOptimizationService.cs — 系统优化服务

| 属性 | 评估 |
|------|------|
| 系统交互深度 | **高** — P/Invoke、注册表、进程管理、服务控制 |
| I/O 密集度 | **高** — 递归目录清理 |
| 框架耦合度 | **中** — 部分功能涉及 UI 通知 |
| 替换难度 | **中高** |
| 预期收益 | **中等** |

**推荐原因：**

- 大量 P/Invoke 调用（`EmptyWorkingSet` 等），Rust 的 FFI 零开销调用更直接
- 递归目录清理在 Rust 中可更高效，减少 .NET 运行时开销
- 注册表操作可通过 `winreg` crate 实现
- 但需注意：大部分操作实际是启动外部进程（`cmd.exe`、`powercfg`、`reg.exe`），语言替换对整体性能影响有限

**Rust crate 推荐：** `windows-sys`、`winreg`、`std::fs`

---

### 5. NetworkConfigService.cs — 网络配置服务

| 属性 | 评估 |
|------|------|
| I/O 密集度 | **高** — SMB 文件复制 + 目录遍历 |
| 框架耦合度 | **低** |
| 替换难度 | **中** |
| 预期收益 | **中等** |

**推荐原因：**

- 文件 I/O 密集场景，Rust 的零拷贝 I/O（`io::copy`）可减少内存拷贝
- SMB 访问本质是 Windows 文件系统 API，Rust 通过 `std::fs` 即可访问 UNC 路径
- 原子文件写入（临时文件 + 重命名）在 Rust 中同样简洁

---

### 6. ProcessHelper.cs — 进程管理辅助

| 属性 | 评估 |
|------|------|
| 进程管理密集度 | **高** — 进程创建、I/O 重定向、进程树终止 |
| 框架耦合度 | **低** |
| 替换难度 | **中** |
| 预期收益 | **中等** |

**推荐原因：**

- Rust 的 `std::process::Command` 更轻量，进程创建开销更低
- Windows 上进程树终止需要 JobObject API，Rust 的 `windows-sys` 可直接调用
- 取消逻辑在 Rust 中可更精确地控制

**Rust crate 推荐：** `std::process`、`windows-sys`

---

### 7. InstallExecutor.cs — 安装执行器

| 属性 | 评估 |
|------|------|
| 进程管理密集度 | **高** |
| 框架耦合度 | **中** — 涉及进度报告和 UI 通知 |
| 替换难度 | **中高** |
| 预期收益 | **有限** |

**说明：** 瓶颈在等待外部安装进程完成，语言替换不会加速安装过程本身。Rust 的优势在于更精细的进程控制和更低的资源占用。

---

## 不推荐 Rust 重写

| 模块 | 原因 |
|------|------|
| HardwareMonitorService.cs / .Sensors.cs | 深度依赖 LibreHardwareMonitor（C# 生态库），Rust 无等价库，替换工程量巨大 |
| HardwareMonitorService.Wmi.cs | WMI 查询瓶颈在 COM/IPC 通信而非语言，Rust 不会带来显著提升 |
| HardwareUpdateService.cs | WPF Dispatcher 调度层，与 UI 框架深度绑定 |
| ServerConnectionService.cs | 纯 UI 状态管理，无计算逻辑 |
| TouchInteractionService.cs | WPF 事件系统绑定，不可剥离 |
| RangeObservableCollection.cs | WPF 数据绑定基础设施 |
| DriverUninstallHelper.cs | WPF UI 对话框依赖 |
| CpuDetectionService.cs | 逻辑简单，WMI 查询是瓶颈 |
| PawnIOService.cs | 功能极简，瓶颈在外部安装程序 |
| TouchDetectionService.cs | 单次 Win32 API 调用 |
| WpsActivationService.cs | 功能极简，无计算逻辑 |
| InputMethodManager.cs | 两个 Win32 API 调用 |
| FormatHelper.cs | 纯格式化逻辑 |
| CircularBuffer.cs | 实现简单，性能差异可忽略 |
| 所有 Views / ViewModels / Controls | WPF UI 层，无法用 Rust 替代 |

---

## 推荐集成策略：混合架构

由于项目是 WPF 应用，UI 层无法替换，建议采用 **Rust 共享库 + C# P/Invoke** 的混合架构：

```
SmartDeployTool (C#/WPF)
  ├── UI 层 (WPF)                    ← 不可替换
  ├── 业务逻辑层 (C#)                ← 保留
  └── 性能关键层 (Rust cdylib)       ← 新增
       ├── deploy_crypto.dll          ← AesEncryption
       ├── deploy_update.dll          ← SHA256 + 流式下载 + ZIP
       └── deploy_parser.dll          ← SDIO 日志解析
```

### 集成方式

1. **创建 Rust 动态库**：将高收益模块编译为 `cdylib` 类型，导出 C 兼容函数
2. **C# 通过 P/Invoke 调用**：使用 `[DllImport]` 调用 Rust 导出函数
3. **数据传递**：使用 C 兼容的结构体和指针，避免字符串序列化开销

### 示例：AesEncryption 的 Rust 导出

```rust
// Rust 侧
#[no_mangle]
pub extern "C" fn aes_encrypt(
    password_ptr: *const u8, password_len: usize,
    plaintext_ptr: *const u8, plaintext_len: usize,
    out_buf: *mut u8, out_len: *mut usize,
) -> i32 {
    // PBKDF2 + AES-GCM 实现
}

// C# 侧
[DllImport("deploy_crypto.dll")]
private static extern int aes_encrypt(
    byte[] password, int passwordLen,
    byte[] plaintext, int plaintextLen,
    byte[] outBuf, out int outLen
);
```

### 实施优先级

| 阶段 | 模块 | 预期收益 | 工作量 |
|------|------|----------|--------|
| 第一阶段 | AesEncryption | 2-5x 加密性能 | 低 |
| 第二阶段 | SdioLogParser | 内存分配大幅减少 | 低 |
| 第三阶段 | UpdateService（SHA256 + 下载） | I/O 与哈希性能提升 | 中 |
| 第四阶段 | SystemOptimizationService（文件清理部分） | 递归 I/O 效率提升 | 中高 |
| 第五阶段 | ProcessHelper + InstallExecutor | 进程管理精细化 | 中高 |

---

## 总结

本项目中最适合 Rust 替换的三个模块是 **AesEncryption**（加密计算密集）、**UpdateService**（I/O + 哈希密集）、**SdioLogParser**（文本解析密集），它们共同特点是：计算/I/O 密集、与 WPF 框架解耦、替换成本低、收益明确。建议优先实施这三个模块的 Rust 重写，通过 cdylib + P/Invoke 方式集成到现有 WPF 应用中。

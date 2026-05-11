# appsettings.yaml 配置详解

> **最后更新：** 2026-05-11  
> **配置文件路径：** `Data/Config/appsettings.yaml`  
> **配置文件格式：** YAML（YamlDotNet 17.1.0 反序列化）

---

## 一、重要说明

### 1.1 YAML 注释支持

**可以在配置文件中添加注释！** 项目使用 YamlDotNet 进行反序列化，会自动忽略 YAML 注释，不影响配置读取。

**注释语法：**
```yaml
# 行首注释
network:
  server_ip: "192.168.1.100"   # 行尾注释
  # share_name: "OldShare"     # 注释掉的配置项
  share_name: "DeployShare"
```

**注意事项：**
- ✅ **读取时**：注释完全安全，YamlDotNet 会忽略所有 `#` 开头的注释内容
- ⚠️ **写回时**：`ThemeService.SaveTheme()` 会写回配置文件，但**注释会丢失**（序列化器固有限制）
- 📝 **当前 Bug**：`ThemeService.SaveTheme()` 仍使用 JSON API 处理 YAML 文件，切换主题时会抛异常（被 catch 吞掉），导致主题无法持久化。修复前**不建议手动添加注释**，因为修复后注释会被清空

**推荐做法：**
- 在常用配置项旁添加简短注释说明用途
- 接受注释会在切换主题时丢失的现实，或定期备份带注释的版本
- 未来修复 `SaveTheme()` 后，可考虑改用 `YamlOptionsProvider.Serializer` 序列化整个对象

---

## 二、配置文件概览

**加载方式：** [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L139-L163) 通过 `YamlOptionsProvider.LoadYamlFile<AppConfiguration>` 一次性加载

**数据流：**
```
appsettings.yaml → AppConfiguration (模型) → IAppConfigProvider (接口) → AppConfigProvider (实现) → 各 Service/Helper/ViewModel (消费)
```

**当前完整内容：**
```yaml
network:
  server_ip: ""
  share_name: ""
  local_cache_path: ""

wps_activation:
  activation_key: "6S0VLUmvzquF0KlSfxNMw/ZIYWvf04Cw3rrIX2QBfDjc+3koPGoRz0xd70Eyrwu8dgeOyRpImsdZyYGOZrnIrZ2pfG+kbI07+w=="
  encrypted: true

update:
  gitee_repo: "soapycactus1703SoapyCactus1703/DeployTool"
  api_base_url: "https://gitee.com/api/v5"
  release_url_template: "https://gitee.com/{0}/releases"
  user_agent: SmartDeployTool-Updater
  default_release_notes: 暂无更新说明
  check_delay_ms: 3000
  http_timeout_minutes: 10

pawnio:
  uninstall_paths: []
  wait_ms: 2000
  short_wait_ms: 1000
  max_retries: 3
  install_args: "-install -silent"

drivers:
  sdio_executables: [SDIO_x64_R829.exe, SDIO_R829.exe]
  driver_360_filename: 360 驱动大师.exe
  sdio_scan_args: "-nogui -verbose:31"
  sdio_install_args: "-nogui -autoinstall -autoclose -verbose:31"
  sdio_single_install_arg: "-install"
  driver_360_args: "-q"
  sdio_encoding: GBK
  intel_driver_name: Intel 显卡驱动

timing:
  update_check_delay_ms: 3000
  progress_animation_interval_ms: 30
  hardware_update_interval_ms: 1000
  uptime_update_interval_seconds: 30

install:
  default_timeout_seconds: 300
  min_timeout_seconds: 30
  msapps_timeout_seconds: 120

log:
  app_name: 西林民高系统工具箱
  max_entries: 1000
  retained_entries: 900
  retention_days: 7
  file_size_limit_mb: 10
  retained_file_count: 10
  cleanup_interval_hours: 1

appearance:
  theme: light
  light_theme_file: Themes/QQNTTheme.xaml
  dark_theme_file: Themes/QQNTTheme.Dark.xaml
```

---

## 三、配置项详解

### 3.1 network — 网络共享配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `server_ip` | string | `""` | SMB 共享服务器的 IP 地址 |
| `share_name` | string | `""` | SMB 共享文件夹名称 |
| `local_cache_path` | string | `""` | 本地缓存目录的绝对路径 |

#### 使用位置

**`server_ip` + `share_name`** 组合构建所有 UNC 网络路径：

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L85-L89) | L85-L89 | 构建 `ServerBasePath`（`\\{ip}\{share}`）、`NetworkFilesPath`、`NetworkConfigPath`、`NetworkPlansPath`、`NetworkDriversPath` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L75) | L75 | 检测驱动库连接：`\\{ip}\{share}\SDIO_Server\drivers` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L118) | L118 | 同步配置文件：`\\{ip}\{share}\Config` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L150) | L150 | 同步部署方案：`\\{ip}\{share}\Plans` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L189) | L189 | 读取版本文件：`\\{ip}\{share}\Config\version.json` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L274) | L274 | 获取服务器文件路径：`\\{ip}\{share}\Files\{category}\{file}` |

**`local_cache_path`** 作为本地缓存根目录：

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L119) | L119 | 本地配置缓存：`{cache}\Config` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L151) | L151 | 本地方案缓存：`{cache}\Plans` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L190) | L190 | 本地版本缓存：`{cache}\version.json` |
| [NetworkConfigService](file:///x:/DeployTool/Services/NetworkConfigService.cs#L279) | L279 | 本地文件缓存：`{cache}\Files\{category}\{file}` |

> ⚠️ **当前状态**：三个字段均为空字符串，SMB 网络功能未配置。构建的 UNC 路径为 `\\\\`，无法正常工作。

---

### 3.2 wps_activation — WPS 激活码配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `activation_key` | string | Base64 密文 | WPS 激活码（可能经 AES-GCM 加密） |
| `encrypted` | bool | `true` | 标记 `activation_key` 是否已加密 |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L71-L76) | L71-L76 | `GetEncryptedActivationKeyBytes()` — 将激活码转为 UTF-8 字节数组；`IsWpsActivationEncrypted` — 判断是否需要解密 |
| [DialogService](file:///x:/DeployTool/Services/DialogService.cs#L53-L61) | L53-L61 | 获取加密字节，传入 `WpsActivationViewModel` |
| [WpsActivationViewModel](file:///x:/DeployTool/ViewModels/WpsActivationViewModel.cs#L95) | L95 | 用户输入密码后通过 AES-GCM 解密，得到明文激活码 |
| [WpsActivationDialog](file:///x:/DeployTool/Views/WpsActivationDialog.xaml.cs#L100) | L100 | 解密后的激活码可复制到剪贴板 |

#### 工作流程

```
appsettings.yaml (加密密文) → AppConfigProvider.GetEncryptedActivationKeyBytes()
  → DialogService 传入 WpsActivationViewModel
    → 用户输入解密密码 → AesEncryption.DecryptToBytes()
      → 明文激活码显示给用户 → 复制到剪贴板
```

---

### 3.3 update — 应用更新配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `gitee_repo` | string | `"soapycactus1703SoapyCactus1703/DeployTool"` | Gitee 仓库路径（格式：`owner/repo`） |
| `api_base_url` | string | `"https://gitee.com/api/v5"` | Gitee API 基础地址 |
| `release_url_template` | string | `"https://gitee.com/{0}/releases"` | 发布页面 URL 模板 |
| `user_agent` | string | `SmartDeployTool-Updater` | HTTP 请求 User-Agent |
| `default_release_notes` | string | `暂无更新说明` | 无更新说明时的默认文案 |
| `check_delay_ms` | int | `3000` | 启动后更新检查延迟 (ms) |
| `http_timeout_minutes` | int | `10` | HttpClient 超时 (分钟) |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L77-L83) | L77-L83 | 读取配置值，提供默认回退 |
| [UpdateService](file:///x:/DeployTool/Services/UpdateService.cs#L71) | L71 | 构建 Gitee API URL：`https://gitee.com/api/v5/repos/{gitee_repo}/releases/latest` |
| [UpdateService](file:///x:/DeployTool/Services/UpdateService.cs#L400) | L400 | 构建发布页面 URL：`https://gitee.com/{gitee_repo}/releases` |

---

### 3.4 pawnio — PawnIO 驱动配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `uninstall_paths` | string[] | `[]` | PawnIO 卸载程序搜索路径列表 |
| `wait_ms` | int | `2000` | 安装后等待时间 (ms) |
| `short_wait_ms` | int | `1000` | 重试间隔 (ms) |
| `max_retries` | int | `3` | 最大重试次数 |
| `install_args` | string | `"-install -silent"` | PawnIO 安装参数 |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L91-L95) | L91-L95 | 暴露 `PawnIOUninstallPaths`、`PawnIOWaitMs`、`PawnIOShortWaitMs`、`PawnIOMaxRetries`、`PawnIOInstallArgs` 属性 |
| [DriverUninstallHelper](file:///x:/DeployTool/Helpers/DriverUninstallHelper.cs#L23-L24) | L23-L24 | 遍历路径列表查找卸载程序；为空时回退到硬编码默认值 `C:\Program Files\PawnIO\uninstall.exe` 和 `C:\Program Files (x86)\PawnIO\uninstall.exe` |

> ⚠️ **当前状态**：`uninstall_paths` 为空数组，回退到硬编码默认路径。

---

### 3.5 drivers — 驱动工具配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `sdio_executables` | string[] | `[SDIO_x64_R829.exe, SDIO_R829.exe]` | SDIO 可执行文件名优先列表 |
| `driver_360_filename` | string | `360 驱动大师.exe` | 360 驱动大师可执行文件名 |
| `sdio_scan_args` | string | `"-nogui -verbose:31"` | SDIO 扫描命令行参数 |
| `sdio_install_args` | string | `"-nogui -autoinstall -autoclose -verbose:31"` | SDIO 批量安装参数 |
| `sdio_single_install_arg` | string | `"-install"` | SDIO 单驱动安装参数 |
| `driver_360_args` | string | `"-q"` | 360 驱动大师启动参数 |
| `sdio_encoding` | string | `GBK` | SDIO 日志编码格式 |
| `intel_driver_name` | string | `Intel 显卡驱动` | Intel 驱动显示名称 |

#### 使用位置

**`sdio_executables`：**

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L97) | L97 | 暴露 `SdioExecutables` 属性 |
| [SdioService](file:///x:/DeployTool/Services/SdioService.cs#L308-L311) | L308-L311 | `GetSdioExePath()` — 按列表顺序查找存在的可执行文件 |

**`driver_360_filename`：**

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L98) | L98 | 暴露 `Driver360Filename` 属性 |
| [SdioService](file:///x:/DeployTool/Services/SdioService.cs#L72) | L72 | `Get360DriverPath()` — 拼接完整路径 `{appDir}\Data\Files\Drivers\{filename}` |

**其他参数：**

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L99-L104) | L99-L104 | 暴露 `SdioScanArgs`、`SdioInstallArgs`、`SdioSingleInstallArg`、`Driver360Args`、`SdioEncoding`、`IntelDriverName` 属性 |

---

### 3.6 timing — 时间间隔配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `update_check_delay_ms` | int | `3000` | 启动后更新检查延迟 (ms) |
| `progress_animation_interval_ms` | int | `30` | 进度动画刷新间隔 (ms) |
| `hardware_update_interval_ms` | int | `1000` | 硬件监控刷新间隔 (ms) |
| `uptime_update_interval_seconds` | int | `30` | 运行时间更新间隔 (秒) |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L106-L108) | L106-L108 | 暴露 `HardwareUpdateIntervalMs`、`ProgressAnimationIntervalMs`、`UptimeUpdateIntervalSeconds` 属性 |
| [HardwareMonitorService](file:///x:/DeployTool/Services/HardwareMonitorService.cs) | - | 使用 `hardware_update_interval_ms` 控制传感器刷新频率 |
| [MainViewModel](file:///x:/DeployTool/ViewModels/MainViewModel.cs) | - | 使用 `uptime_update_interval_seconds` 更新运行时间 |

> 💡 **调优建议**：低端设备可增大 `hardware_update_interval_ms` 以降低 CPU 占用。

---

### 3.7 install — 安装超时配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `default_timeout_seconds` | int | `300` | 安装默认超时 (秒) |
| `min_timeout_seconds` | int | `30` | 安装最小超时 (秒) |
| `msapps_timeout_seconds` | int | `120` | Microsoft 应用安装超时 (秒) |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L110-L112) | L110-L112 | 暴露 `DefaultTimeoutSeconds`、`MinTimeoutSeconds`、`MsAppsTimeoutSeconds` 属性 |
| [InstallExecutor](file:///x:/DeployTool/Services/InstallExecutor.cs) | - | 根据安装类型选择超时时间 |

> ⚠️ **网络共享安装大型软件时**：300 秒可能不够，可增大 `default_timeout_seconds`。

---

### 3.8 log — 日志配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `app_name` | string | `西林民高系统工具箱` | 应用显示名称（影响日志标题） |
| `max_entries` | int | `1000` | 内存日志最大条数 |
| `retained_entries` | int | `900` | 日志截断后保留条数 |
| `retention_days` | int | `7` | 日志文件保留天数 |
| `file_size_limit_mb` | int | `10` | 单个日志文件大小限制 (MB) |
| `retained_file_count` | int | `10` | 日志文件保留数量 |
| `cleanup_interval_hours` | int | `1` | 日志清理定时器间隔 (小时) |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L114-L120) | L114-L120 | 暴露 `AppName`、`LogMaxEntries`、`LogRetainedEntries`、`LogRetentionDays`、`LogFileSizeLimitMb`、`LogRetainedFileCount`、`LogCleanupIntervalHours` 属性 |
| [LogService](file:///x:/DeployTool/Services/LogService.cs#L57-L67) | L57-L67 | 使用配置值控制日志行为 |

> 💡 **运维配置**：不同客户对内存占用、磁盘空间有不同要求，可调整这些值。

---

### 3.9 appearance — 外观主题配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `theme` | string | `light` | UI 主题模式，可选 `"light"` 或 `"dark"` |
| `light_theme_file` | string | `Themes/QQNTTheme.xaml` | 浅色主题文件路径 |
| `dark_theme_file` | string | `Themes/QQNTTheme.Dark.xaml` | 深色主题文件路径 |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [App.xaml.cs](file:///x:/DeployTool/App.xaml.cs#L47-L49) | L47-L49 | 启动时读取并应用主题 |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L34) | L34 | 构造时读取初始主题模式 |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L43-L48) | L43-L48 | `ToggleTheme()` — 切换主题并调用 `SaveTheme()` |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L87-L123) | L87-L123 | `SaveTheme()` — 将当前主题写回 appsettings.yaml（**唯一会写回配置的操作**） |
| [MainViewModel](file:///x:/DeployTool/ViewModels/MainViewModel.cs#L119-L122) | L119-L122 | `ToggleThemeCommand` 绑定到 UI 切换按钮 |

> ⚠️ **特殊说明**：
> - `appearance.theme` 是**唯一被应用自身写回的配置项**
> - `ThemeService.SaveTheme()` 当前使用 JSON API 处理 YAML 文件，存在 Bug，导致主题无法持久化
> - 修复后，写回操作会清空所有注释（序列化器固有限制）

---

## 四、配置项统计

| 节 | 配置项数 | 可写回 |
|----|----------|--------|
| network | 3 | ❌ |
| wps_activation | 2 | ❌ |
| update | 7 | ❌ |
| pawnio | 5 | ❌ |
| drivers | 8 | ❌ |
| timing | 4 | ❌ |
| install | 3 | ❌ |
| log | 7 | ❌ |
| appearance | 3 | ✅ (ThemeService) |
| **合计** | **42** | |

---

## 五、技术细节

### 5.1 YAML 反序列化器配置

[YamlOptionsProvider.cs](file:///x:/DeployTool/Services/YamlOptionsProvider.cs#L11-L14)：

```csharp
public static readonly IDeserializer Deserializer = new DeserializerBuilder()
    .WithNamingConvention(UnderscoredNamingConvention.Instance)  // 支持 snake_case
    .IgnoreUnmatchedProperties()  // 忽略模型中不存在的属性
    .Build();
```

**特性：**
- 支持 `snake_case` 命名约定（YAML 中的 `server_ip` 自动映射到 C# 的 `ServerIp`）
- 忽略未匹配的属性（配置文件中有多余字段不会抛异常）
- 自动处理类型转换（字符串转整数、布尔值等）

### 5.2 配置文件加载流程

[AppConfigProvider.cs](file:///x:/DeployTool/Services/AppConfigProvider.cs#L125-L163)：

```csharp
public AppConfigProvider()
{
    _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
        AppConstants.Paths.DataDir, AppConstants.Paths.ConfigDir, 
        AppConstants.Paths.AppSettingsFile);
    _configuration = LoadConfiguration();
}

private AppConfiguration LoadConfiguration()
{
    if (File.Exists(_configFilePath))
    {
        var config = YamlOptionsProvider.LoadYamlFile<AppConfiguration>(_configFilePath);
        if (config != null)
        {
            return config;
        }
    }
    return new AppConfiguration();  // 返回默认空配置
}
```

**容错机制：**
- 文件不存在时返回默认空配置（不抛异常）
- 反序列化失败时返回 `null`，调用方使用默认值
- 支持热重载：`Reload()` 方法重新加载配置

### 5.3 主题保存 Bug 说明

[ThemeService.cs:85-123](file:///x:/DeployTool/Services/ThemeService.cs#L85-L123) 当前实现：

```csharp
public void SaveTheme()
{
    // ❌ 错误：把 YAML 当 JSON 读取
    var json = File.ReadAllText(_configFilePath);
    using var doc = JsonDocument.Parse(json);  // 抛异常！
    
    // ❌ 错误：用 JSON Writer 写回，即使不崩溃也会把 YAML 变成 JSON
    using var writer = new Utf8JsonWriter(stream, ...);
}
```

**影响：**
- 切换主题时抛异常（被 catch 吞掉，用户无感知）
- 主题设置无法持久化，重启后恢复原状
- 文件内容不会被破坏（异常时未写入）

**修复方案：**
使用 `YamlOptionsProvider.Serializer` 序列化整个 `AppConfiguration` 对象：

```csharp
public void SaveTheme()
{
    var config = _configProvider.Configuration;
    config.Appearance ??= new AppearanceConfig();
    config.Appearance.Theme = _isDarkMode ? "dark" : "light";
    
    var yaml = YamlOptionsProvider.Serialize(config);
    File.WriteAllText(_configFilePath, yaml, Encoding.UTF8);
    _configProvider.Reload();
}
```

**副作用：**
- 序列化后**所有注释会丢失**（YamlDotNet 不保留注释信息）
- 配置项顺序可能改变（按 C# 模型属性顺序）

---

## 六、最佳实践

### 6.1 添加注释

```yaml
network:
  # === SMB 网络共享配置 ===
  # 格式：\\{server_ip}\{share_name}
  server_ip: "192.168.1.100"    # 服务器 IP
  share_name: "DeployShare"      # 共享文件夹名
  
  # 本地缓存路径，为空时使用临时目录
  local_cache_path: "D:\DeployCache"
```

### 6.2 备份带注释的版本

由于切换主题会丢失注释，建议：
1. 维护一个 `appsettings.template.yaml` 模板文件，包含完整注释
2. 实际使用的 `appsettings.yaml` 不带注释
3. 需要修改时参考模板文件

### 6.3 环境差异化配置

不同部署环境使用不同配置：

```yaml
# 开发环境
network:
  server_ip: "127.0.0.1"
  share_name: "DevShare"

# 生产环境
network:
  server_ip: "192.168.1.100"
  share_name: "DeployShare"
```

部署时根据环境替换配置文件。

---

## 七、常见问题

### Q1: 修改配置后需要重启吗？
**A:** 大部分配置需要重启才能生效。`appearance.theme` 可实时切换，`network.*` 相关配置需要重启才能重新构建网络路径。

### Q2: 配置文件损坏了怎么办？
**A:** 应用会回退到默认空配置，不会崩溃。手动修复或从备份恢复即可。

### Q3: 可以添加自定义配置节吗？
**A:** 可以，但需要在 `AppConfiguration` 模型中添加对应属性才能被读取。未定义的节会被 `IgnoreUnmatchedProperties()` 忽略。

### Q4: 字符串值什么时候需要引号？
**A:** 
- 包含特殊字符（`#`、`:`、`{`、`}` 等）时必须加引号
- 纯数字字符串建议加引号（避免被解析为数字）
- 布尔值字符串（`"true"`、`"false"`）必须加引号
- 路径字符串建议加引号（避免反斜杠转义）

示例：
```yaml
# 正确示范
update:
  user_agent: "SmartDeployTool-Updater"  # 包含连字符
  default_release_notes: "暂无更新说明"   # 中文
  check_delay_ms: 3000                    # 纯数字，可不加引号

pawnio:
  install_args: "-install -silent"        # 包含空格和连字符
```

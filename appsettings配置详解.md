# appsettings.json 配置详解

## 一、配置文件概览

**文件路径：** `Data/Config/appsettings.json`

**加载方式：** [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L70-L100) 在构造时通过 `JsonSerializer.Deserialize<AppConfiguration>` 一次性加载

**数据流：**

```
appsettings.json → AppConfiguration (模型) → IAppConfigProvider (接口) → AppConfigProvider (实现) → 各 Service/Helper/ViewModel (消费)
```

**当前完整内容：**

```json
{
  "network": {
    "server_ip": "",
    "share_name": "",
    "local_cache_path": ""
  },
  "wps_activation": {
    "activation_key": "6S0VLUmvzquF0KlSfxNMw/ZIYWvf04Cw3rrIX2QBfDjc+3koPGoRz0xd70Eyrwu8dgeOyRpImsdZyYGOZrnIrZ2pfG+kbI07+w==",
    "encrypted": true
  },
  "update": {
    "gitee_repo": "soapycactus1703SoapyCactus1703/DeployTool"
  },
  "pawnio": {
    "uninstall_paths": []
  },
  "drivers": {
    "sdio_executables": ["SDIO_x64_R829.exe", "SDIO_R829.exe"],
    "driver_360_filename": "360驱动大师.exe"
  },
  "appearance": {
    "theme": "light"
  }
}
```

---

## 二、现有配置项详解

### 2.1 network — 网络共享配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `server_ip` | string | `""` | SMB 共享服务器的 IP 地址 |
| `share_name` | string | `""` | SMB 共享文件夹名称 |
| `local_cache_path` | string | `""` | 本地缓存目录的绝对路径 |

#### 使用位置

**`server_ip` + `share_name`** 组合构建所有 UNC 网络路径：

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L47-L51) | L47-L51 | 构建 `ServerBasePath`（`\\{ip}\{share}`）、`NetworkFilesPath`、`NetworkConfigPath`、`NetworkPlansPath`、`NetworkDriversPath` |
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

### 2.2 wps_activation — WPS 激活码配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `activation_key` | string | Base64 密文 | WPS 激活码（可能经 AES-GCM 加密） |
| `encrypted` | bool | `true` | 标记 `activation_key` 是否已加密 |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L39-L43) | L39-L43 | `GetEncryptedActivationKeyBytes()` — 将激活码转为 UTF-8 字节数组 |
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L44) | L44 | `IsWpsActivationEncrypted` — 判断是否需要解密 |
| [DialogService](file:///x:/DeployTool/Services/DialogService.cs#L53-L61) | L53-L61 | 获取加密字节，传入 `WpsActivationViewModel` |
| [WpsActivationViewModel](file:///x:/DeployTool/ViewModels/WpsActivationViewModel.cs#L95) | L95 | 用户输入密码后通过 AES-GCM 解密，得到明文激活码 |
| [WpsActivationDialog](file:///x:/DeployTool/Views/WpsActivationDialog.xaml.cs#L100) | L100 | 解密后的激活码可复制到剪贴板 |

#### 工作流程

```
appsettings.json (加密密文) → AppConfigProvider.GetEncryptedActivationKeyBytes()
  → DialogService 传入 WpsActivationViewModel
    → 用户输入解密密码 → AesEncryption.DecryptToBytes()
      → 明文激活码显示给用户 → 复制到剪贴板
```

---

### 2.3 update — 应用更新配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `gitee_repo` | string | `"soapycactus1703SoapyCactus1703/DeployTool"` | Gitee 仓库路径（格式：`owner/repo`） |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L45) | L45 | 读取配置值，为空时回退到 `AppConstants.Update.DefaultGiteeRepo` |
| [UpdateService](file:///x:/DeployTool/Services/UpdateService.cs#L71) | L71 | 构建 Gitee API URL：`https://gitee.com/api/v5/repos/{gitee_repo}/releases/latest` |
| [UpdateService](file:///x:/DeployTool/Services/UpdateService.cs#L400) | L400 | 构建发布页面 URL：`https://gitee.com/{gitee_repo}/releases` |

---

### 2.4 pawnio — PawnIO 驱动配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `uninstall_paths` | string[] | `[]` | PawnIO 卸载程序搜索路径列表 |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L52) | L52 | 暴露 `PawnIOUninstallPaths` 属性 |
| [DriverUninstallHelper](file:///x:/DeployTool/Helpers/DriverUninstallHelper.cs#L23-L24) | L23-L24 | 遍历路径列表查找卸载程序；为空时回退到硬编码默认值 `C:\Program Files\PawnIO\uninstall.exe` 和 `C:\Program Files (x86)\PawnIO\uninstall.exe` |

> ⚠️ **当前状态**：为空数组，回退到硬编码默认路径。

---

### 2.5 drivers — 驱动工具配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `sdio_executables` | string[] | `["SDIO_x64_R829.exe", "SDIO_R829.exe"]` | SDIO 可执行文件名优先列表 |
| `driver_360_filename` | string | `"360驱动大师.exe"` | 360 驱动大师可执行文件名 |

#### 使用位置

**`sdio_executables`：**

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L53) | L53 | 暴露 `SdioExecutables` 属性 |
| [SdioService](file:///x:/DeployTool/Services/SdioService.cs#L308-L311) | L308-L311 | `GetSdioExePath()` — 按列表顺序查找存在的可执行文件 |

**`driver_360_filename`：**

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [AppConfigProvider](file:///x:/DeployTool/Services/AppConfigProvider.cs#L54) | L54 | 暴露 `Driver360Filename` 属性 |
| [SdioService](file:///x:/DeployTool/Services/SdioService.cs#L72) | L72 | `Get360DriverPath()` — 拼接完整路径 `{appDir}\Data\Files\Drivers\{filename}` |

---

### 2.6 appearance — 外观主题配置

| 键 | 类型 | 当前值 | 含义 |
|---|---|---|---|
| `theme` | string | `"light"` | UI 主题模式，可选 `"light"` 或 `"dark"` |

#### 使用位置

| 使用者 | 文件 | 用途 |
|--------|------|------|
| [App.xaml.cs](file:///x:/DeployTool/App.xaml.cs#L47-L49) | L47-L49 | 启动时读取并应用主题 |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L34) | L34 | 构造时读取初始主题模式 |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L43-L48) | L43-L48 | `ToggleTheme()` — 切换主题并调用 `SaveTheme()` |
| [ThemeService](file:///x:/DeployTool/Services/ThemeService.cs#L87-L125) | L87-L125 | `SaveTheme()` — 将当前主题写回 appsettings.json（唯一会写回配置的操作） |
| [MainViewModel](file:///x:/DeployTool/ViewModels/MainViewModel.cs#L119-L122) | L119-L122 | `ToggleThemeCommand` 绑定到 UI 切换按钮 |

> 📝 **特殊说明**：`appearance.theme` 是唯一被应用自身写回的配置项。`ThemeService.SaveTheme()` 使用 `JsonDocument` 逐属性重写，仅修改 `appearance.theme` 字段，保留其他配置不变。

---

## 三、可扩展配置项建议

以下值当前硬编码在 [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs) 或代码中，建议迁移至 appsettings.json 以实现无需重新编译即可调整。

### 3.1 高优先级（强烈建议迁移）

不同部署环境、不同客户场景下几乎必然需要修改的值。

#### update 节扩展

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `api_base_url` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L55) | `"https://gitee.com/api/v5"` | Gitee API 基础地址 | 切换代码托管平台时必须修改；当前硬编码为 `UpdateService` 的 `private const` |
| `release_url_template` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L56) | `"https://gitee.com/{0}/releases"` | 发布页面 URL 模板 | 与 `api_base_url` 同理，切换平台时需修改 |
| `user_agent` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L58) | `"SmartDeployTool-Updater"` | HTTP 请求 User-Agent | 品牌定制、API 访问策略可能需要不同 UA |
| `check_delay_ms` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L109) | `3000` | 启动后更新检查延迟(ms) | 网络环境差时需更长延迟，内网可缩短 |
| `default_release_notes` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L61) | `"暂无更新说明"` | 无更新说明时的默认文案 | 本地化/品牌定制需求 |

#### timing 节（新增）

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `hardware_update_interval_ms` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L111) | `1000` | 硬件监控刷新间隔(ms) | 直接影响 CPU 占用；低端设备需更长间隔 |
| `uptime_update_interval_seconds` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L112) | `30` | 运行时间更新间隔(秒) | 可调参数，无需重新编译 |

#### install 节（新增）

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `default_timeout_seconds` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L155) | `300` | 安装默认超时(秒) | 网络共享安装大型软件时 300 秒可能不够 |
| `min_timeout_seconds` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L156) | `30` | 安装最小超时(秒) | 策略性参数，不同场景需不同下限 |
| `msapps_timeout_seconds` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L157) | `120` | Microsoft 应用安装超时(秒) | 与网络速度、应用大小强相关 |

#### pawnio 节扩展

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `wait_ms` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L163) | `2000` | 安装后等待时间(ms) | 慢速设备需更长等待 |
| `short_wait_ms` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L164) | `1000` | 重试间隔(ms) | 同上 |
| `max_retries` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L165) | `3` | 最大重试次数 | 慢速设备需更多重试 |
| `install_args` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L42) | `"-install -silent"` | PawnIO 安装参数 | 版本升级可能改变参数格式 |

#### log 节（新增）

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `app_name` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L138) | `"西林民高系统工具箱"` | 应用显示名称 | 品牌标识，不同客户需不同名称；影响日志、更新脚本、清理脚本标题 |
| `max_entries` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L142) | `1000` | 内存日志最大条数 | 不同客户对内存占用有不同要求 |
| `retained_entries` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L143) | `900` | 日志截断后保留条数 | 同上 |
| `retention_days` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L144) | `7` | 日志文件保留天数 | 运维配置的典型内容 |

#### 代码中的硬编码魔法值（非 AppConstants）

| 建议键名 | 当前位置 | 当前值 | 含义 |
|----------|----------|--------|------|
| `http_timeout_minutes` | [App.xaml.cs](file:///x:/DeployTool/App.xaml.cs#L118) | `10` | HttpClient 超时(分钟) |
| `file_size_limit_mb` | [LogService.cs](file:///x:/DeployTool/Services/LogService.cs#L57) | `10` | 单个日志文件大小限制(MB) |
| `retained_file_count` | [LogService.cs](file:///x:/DeployTool/Services/LogService.cs#L59) | `10` | 日志文件保留数量 |
| `cleanup_interval_hours` | [LogService.cs](file:///x:/DeployTool/Services/LogService.cs#L67) | `1` | 日志清理定时器间隔(小时) |

---

### 3.2 中优先级（建议迁移）

特定场景下需要修改，迁移后可提高灵活性。

#### drivers 节扩展

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `sdio_scan_args` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L38) | `"-nogui -verbose:31"` | SDIO 扫描命令行参数 | SDIO 版本升级可能改变参数；verbose 级别调试/生产不同 |
| `sdio_install_args` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L39) | `"-nogui -autoinstall -autoclose -verbose:31"` | SDIO 批量安装参数 | 同上 |
| `sdio_single_install_arg` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L40) | `"-install"` | SDIO 单驱动安装参数 | 同上 |
| `driver_360_args` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L41) | `"-q"` | 360 驱动大师启动参数 | 版本变化可能改变参数 |
| `sdio_encoding` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L49) | `"GBK"` | SDIO 日志编码格式 | SDIO 未来版本可能改用 UTF-8 |

#### Intel 驱动代际配置

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `intel_6to12_gen` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L43) | `"Intel_Graphics_6-12gen"` | 6-12 代 Intel 驱动目录名 | 新增代际（13+代）时需修改代码 |
| `intel_3to5_gen` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L44) | `"Intel_Graphics_3-5gen"` | 3-5 代 Intel 驱动目录名 | 同上 |
| `intel_6to12_gen_key` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L45) | `"6-12"` | 6-12 代识别关键字 | 同上 |
| `intel_driver_name` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L46) | `"Intel显卡驱动"` | Intel 驱动显示名称 | 本地化/品牌定制 |

#### 路径与名称配置

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `sdio_client_dir` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L21) | `"SDIO_Client"` | SDIO 本地客户端目录名 | 不同部署目录结构可能不同 |
| `sdio_server_drivers_dir` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L22) | `"SDIO_Server\\drivers"` | 服务器端驱动目录名 | 同上 |
| `pawnio_dir` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L23) | `"PawnIO"` | PawnIO 安装目录名 | 版本变化可能改变 |
| `pawnio_installer` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L24) | `"PawnIO_setup.exe"` | PawnIO 安装程序文件名 | 同上 |
| `pawnio_util_exe` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L25) | `"PawnIOUtil.exe"` | PawnIO 工具可执行文件名 | 同上 |

#### 显示文本配置

| 建议键名 | 当前位置 | 当前值 | 含义 | 迁移理由 |
|----------|----------|--------|------|----------|
| `plan_old_computer` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L67) | `"旧电脑"` | 旧电脑方案显示名 | 本地化/品牌定制 |
| `plan_new_computer` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L68) | `"新电脑"` | 新电脑方案显示名 | 同上 |
| `custom_deploy_display_name` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L72) | `"自定义部署"` | 自定义部署显示名 | 同上 |
| `custom_deploy_description` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L73) | `"用户自定义选择的软件部署"` | 自定义部署描述 | 同上 |
| `custom_deploy_category` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L74) | `"自定义"` | 自定义部署分类名 | 同上 |
| `migrate_prompt` | [AppConstants.cs](file:///x:/DeployTool/Constants/AppConstants.cs#L75) | `"迁移用户文件夹至D盘"` | 迁移提示文本 | 同上 |

---

### 3.3 不建议迁移的常量

以下值属于程序内部协议/标识符/系统固定值，修改会导致功能异常，应保留为代码常量。

| 类别 | 常量示例 | 原因 |
|------|----------|------|
| SDIO 解析标记 | `DeviceInfoMarker`、`DriverInfoMarker`、`ManagerPrintStart` 等 | 由外部程序输出格式决定，修改会导致解析失败 |
| 安装类型标识 | `InstallerTypeAppx`、`InstallerTypeBatch` 等 | 内部类型标识符，与 JSON 配置文件中的值对应 |
| Windows 系统值 | `ExitCodeRebootRequired=3010`、`PowerPlan` GUID | Windows 系统固定值 |
| 注册表路径 | `WindowsNtCurrentVersion` 等 | Windows 注册表固定路径 |
| 内部标识符 | `ComponentKeys`、`SpecialItems`、`ThemeDictionaryKey` | 程序内部逻辑标识 |

---

## 四、建议的完整 appsettings.json 结构

将高优先级和中优先级候选全部纳入后的完整结构：

```json
{
  "network": {
    "server_ip": "",
    "share_name": "",
    "local_cache_path": ""
  },
  "wps_activation": {
    "activation_key": "",
    "encrypted": false
  },
  "update": {
    "gitee_repo": "soapycactus1703SoapyCactus1703/DeployTool",
    "api_base_url": "https://gitee.com/api/v5",
    "release_url_template": "https://gitee.com/{0}/releases",
    "user_agent": "SmartDeployTool-Updater",
    "default_release_notes": "暂无更新说明",
    "check_delay_ms": 3000,
    "http_timeout_minutes": 10
  },
  "pawnio": {
    "uninstall_paths": [],
    "wait_ms": 2000,
    "short_wait_ms": 1000,
    "max_retries": 3,
    "install_args": "-install -silent"
  },
  "drivers": {
    "sdio_executables": ["SDIO_x64_R829.exe", "SDIO_R829.exe"],
    "driver_360_filename": "360驱动大师.exe",
    "sdio_scan_args": "-nogui -verbose:31",
    "sdio_install_args": "-nogui -autoinstall -autoclose -verbose:31",
    "sdio_single_install_arg": "-install",
    "driver_360_args": "-q",
    "sdio_encoding": "GBK",
    "intel_6to12_gen": "Intel_Graphics_6-12gen",
    "intel_3to5_gen": "Intel_Graphics_3-5gen",
    "intel_6to12_gen_key": "6-12",
    "intel_driver_name": "Intel显卡驱动"
  },
  "timing": {
    "update_check_delay_ms": 3000,
    "progress_animation_interval_ms": 30,
    "hardware_update_interval_ms": 1000,
    "uptime_update_interval_seconds": 30
  },
  "install": {
    "default_timeout_seconds": 300,
    "min_timeout_seconds": 30,
    "msapps_timeout_seconds": 120
  },
  "log": {
    "app_name": "西林民高系统工具箱",
    "max_entries": 1000,
    "retained_entries": 900,
    "retention_days": 7,
    "file_size_limit_mb": 10,
    "retained_file_count": 10,
    "cleanup_interval_hours": 1
  },
  "appearance": {
    "theme": "light",
    "light_theme_file": "Themes/QQNTTheme.xaml",
    "dark_theme_file": "Themes/QQNTTheme.Dark.xaml"
  }
}
```

---

## 五、配置项统计

### 现有配置项

| 节 | 配置项数 | 可写回 |
|----|----------|--------|
| network | 3 | ❌ |
| wps_activation | 2 | ❌ |
| update | 1 | ❌ |
| pawnio | 1 | ❌ |
| drivers | 2 | ❌ |
| appearance | 1 | ✅ (ThemeService) |
| **合计** | **10** | |

### 建议新增配置项

| 优先级 | 节 | 新增项数 | 典型代表 |
|--------|-----|----------|----------|
| 高 | update 扩展 | +6 | `api_base_url`、`user_agent`、`check_delay_ms` |
| 高 | timing 新增 | +4 | `hardware_update_interval_ms` |
| 高 | install 新增 | +3 | `default_timeout_seconds` |
| 高 | pawnio 扩展 | +4 | `wait_ms`、`max_retries` |
| 高 | log 新增 | +7 | `app_name`、`retention_days` |
| 中 | drivers 扩展 | +9 | `sdio_scan_args`、`intel_6to12_gen` |
| 中 | 路径/名称 | +10 | `sdio_client_dir`、`plan_old_computer` |
| 中 | appearance 扩展 | +2 | `light_theme_file`、`dark_theme_file` |
| **合计** | | **+45** | |

迁移后总配置项：10（现有）+ 45（新增）= **55 个配置项**，覆盖应用行为的绝大部分可调参数。

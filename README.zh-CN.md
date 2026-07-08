# PingTray Windows 版

[English](README.md)

PingTray 是 [jedisct1/pingbar](https://github.com/jedisct1/pingbar) 的
Windows 原生实现。原项目 PingBar 是一款轻量的 macOS 菜单栏网络监控工具；本项目在
Windows 托盘中延续这一核心体验：实时查看延迟、丢包、活动网络接口、DNS 解析器和
网络认证页面状态，并支持在托盘菜单中一键切换 DNS。

## 截图

<img src="docs/images/tray-menu-zh-CN.png" alt="PingTray 托盘菜单" width="560">

<img src="docs/images/preferences-zh-CN.png" alt="PingTray 设置窗口" width="640">

## 与 PingBar 原项目的关系

PingTray 的功能设计参考了原项目
[jedisct1/pingbar](https://github.com/jedisct1/pingbar)。PingBar 是基于
Swift/AppKit 的 macOS 菜单栏应用；本仓库面向 Windows 平台，使用 .NET、WPF 和
Windows 网络 API 重新实现相近的网络监控与 DNS 管理体验。

本仓库不是 PingBar 的 macOS 上游仓库。macOS 版本发布、Homebrew 安装和 Swift/AppKit
相关问题请前往原 PingBar 仓库；Windows 托盘、Windows DNS 切换、WPF 界面和 .NET
构建相关问题请在本仓库处理。

## Windows 版相对原项目的优化与适配

- 使用 WPF 和 `H.NotifyIcon.Wpf` 实现 Windows 原生托盘应用。
- .NET 10 解决方案拆分为 Core、Platform、Presentation 和 App，职责更清晰。
- ViewModel 与 UI 框架解耦，后续可以把 WPF 宿主替换为 WinUI 3。
- 支持英文和简体中文本地化，可自动跟随 Windows 语言，也可手动切换。
- 通过提升权限的 `netsh` 切换 Windows DNS，仅在用户执行 DNS 操作时触发 UAC。
- 使用当前用户的 `Run` 注册表项实现登录时启动。
- 设置保存为 `%APPDATA%\PingTray\settings.json` 下的 JSON 文件。
- 通过 `System.Net.NetworkInformation` 和 Windows 路由 API 获取网络接口与 DNS 状态。
- 支持 Windows 单实例运行。
- 使用 xUnit 覆盖核心逻辑、平台服务和展示状态。

## 功能

- 实时网络状态：探测可配置的 HTTP/HTTPS 目标，并在同一个托盘图标中展示延迟和丢包状态。
- 历史延迟图：用 sparkline 展示近期延迟，并提供平均值、中位数、最小值和最大值。
- 丢包监控：被动模式使用常规探测结果，主动模式使用可配置的额外并发探测。
- 网络接口信息：展示活动网络接口和本机 IP 地址。
- DNS 解析器展示：展示默认路由对应的当前 DNS 解析器。
- DNS 管理：可在系统默认、dnscrypt-proxy、Cloudflare、Google、Quad9、114DNS 和自定义 DNS 之间切换。
- 网络认证页面处理：检测登录页后可临时恢复系统默认 DNS，并在网络恢复后还原自定义 DNS。
- 设置窗口：配置探测间隔、阈值、丢包模式、DNS 行为、语言和登录时启动。
- 轻量原生应用：不依赖 Electron、Python 运行时，也不安装后台服务。

## 运行要求

- Windows 10 或 Windows 11。
- 修改 DNS 需要管理员确认。

PingTray 监控网络状态不需要提权。只有在选择 DNS 选项时才需要提权，因为 Windows DNS
配置会通过 `netsh` 应用。

Release 压缩包是自包含版本。使用 GitHub Releases 中的 zip 文件不需要安装 .NET SDK。
只有从源码构建时才需要 .NET 10 SDK。

## 下载与安装

请从 [最新 GitHub Release](../../releases/latest) 下载对应的 zip 文件：

| 文件 | 适用场景 |
|---|---|
| `PingTray-v0.1.0-win-x64.zip` | 大多数 Intel 或 AMD 64 位 Windows 10/11 电脑。 |
| `PingTray-v0.1.0-win-arm64.zip` | Windows on Arm 设备，例如 Snapdragon 笔记本。 |
| `PingTray-v0.1.0-win-x86.zip` | 32 位 Windows。只有明确需要 x86 时才使用。 |

运行 PingTray：

1. 下载与 Windows 架构匹配的 zip 文件。
2. 将 zip 解压到你有写入权限的目录，例如 `C:\Tools\PingTray` 或用户目录下的文件夹。
3. 运行 `PingTray.exe`。
4. 在 Windows 通知区域找到 PingTray 图标。它可能会先出现在隐藏托盘图标菜单中。
5. 从托盘菜单打开 **设置…**，调整目标主机、Ping 间隔、丢包模式、DNS 行为、语言和登录时启动。

如果 Windows SmartScreen 提示应用来自未知发布者，请仅在确认 zip 来自本仓库 GitHub
Releases 页面时，选择 **更多信息**，然后选择 **仍要运行**。

更新时，下载 GitHub Releases 中的新 zip，退出 PingTray，替换旧的解压目录，然后重新启动
`PingTray.exe`。你的设置会保留在 `%APPDATA%\PingTray\settings.json`。

## 构建与运行

```sh
dotnet build PingTray.slnx
dotnet test PingTray.slnx
dotnet run --project PingTray.App/PingTray.App.csproj
```

发布本地 Release 版本：

```sh
dotnet publish PingTray.App/PingTray.App.csproj -c Release
```

应用设置保存位置：

```text
%APPDATA%\PingTray\settings.json
```

## 使用方式

1. 启动 PingTray。
2. 在 Windows 通知区域找到托盘图标。
3. 点击图标查看延迟、丢包、网络接口、DNS 状态和 DNS 操作。
4. 打开 **设置…** 自定义监控和 DNS 行为。

默认目标主机为：

```text
https://www.google.com
```

## 菜单概览

- 网络状态：当前延迟和连接状态。
- 趋势：近期延迟样本的 sparkline。
- 统计：平均值、中位数、最低值和最高值。
- 丢包：当前丢包率、模式和采集进度。
- 网络接口：活动本地地址和适配器名称。
- DNS：当前解析器概览和一键 DNS 切换。
- 设置：所有可配置项。

## DNS 管理

PingTray 为默认网络接口提供一键 DNS 切换：

- 系统默认：使用当前网络的默认 DNS 配置。
- dnscrypt-proxy (`127.0.0.1`)：使用本地加密 DNS 代理。
- Cloudflare (`1.1.1.1`)。
- Google (`8.8.8.8`)。
- Quad9 (`9.9.9.9`)。
- 114DNS (`114.114.114.114`)。
- 自定义 DNS：用户自定义 IP 地址，可附带显示名称。

DNS 修改需要管理员确认，可能触发 Windows UAC 提示。

## 配置项

| 配置 | 说明 | 默认值 |
|---|---|---|
| Ping 间隔 | 探测目标的时间间隔，单位为秒。 | `5.0` |
| 目标主机 | 要探测的 HTTP/HTTPS URL。 | `https://www.google.com` |
| 高延迟阈值 | 进入警告状态的延迟阈值，单位为毫秒。 | `200` |
| 自定义 DNS | 可选 DNS 服务器，可附带显示名称。 | 空 |
| 丢包模式 | 使用被动主探测结果，或使用主动并发探测。 | `Passive` |
| 主动探测间隔 | 主动丢包探测的运行间隔。 | `30.0` |
| 单次主动探测数量 | 每次主动并发探测的 HEAD 请求数量。 | `5` |
| 丢包统计窗口 | 用于计算丢包率的近期结果数量。 | `50` |
| 丢包警告阈值 | 进入警告状态的丢包百分比。 | `3.0` |
| 丢包严重阈值 | 进入严重状态的丢包百分比。 | `10.0` |
| 显示网络接口 | 是否在托盘菜单中显示活动网络接口。 | `true` |
| DNS 自动恢复 | 网络不可用时将 DNS 恢复为系统默认。 | `false` |
| 还原自定义 DNS | 网络恢复后还原自定义 DNS。 | `false` |
| 语言 | 自动、英文或简体中文。 | `Automatic` |
| 登录时启动 | 用户登录时启动 PingTray。 | `false` |

## 状态图标

托盘图标同时表达延迟和丢包状态：

| 元素 | 状态 | 含义 |
|---|---|---|
| 中心填充 | 绿色、黄色、橙色、红色 | 延迟严重程度递增。 |
| 中心填充 | 紫色 | 检测到网络认证页面。 |
| 中心填充 | 深灰色 | 网络不可用。 |
| 外环 | 绿色 | 丢包低于警告阈值。 |
| 外环 | 黄色 | 丢包高于警告阈值。 |
| 外环 | 红色 | 丢包高于严重阈值。 |
| 外环 | 灰色 | 正在采集足够的丢包样本。 |

## 丢包模式

- 被动模式：只使用常规定时探测结果，不产生额外流量。
- 主动模式：对同一目标额外发起并发 HEAD 请求，用于更快或更密集地采样丢包。

网络认证页面检测结果不会计入丢包统计。

## 网络认证页面处理

启用后，PingTray 可以：

1. 检测酒店、机场、办公网络等 Wi-Fi 登录页面。
2. 将自定义 DNS 临时恢复为系统默认，使登录页面可以打开。
3. 网络恢复后重新应用自定义 DNS。

## 架构

| 项目 | 目标框架 | 职责 |
|---|---|---|
| `PingTray.Core` | `net10.0` | 无操作系统和 UI 依赖的业务逻辑：模型、`PingManager`、`LossTracker`、`DnsAutoRevertController`、格式化、颜色逻辑和服务接口。 |
| `PingTray.Platform` | `net10.0-windows` | Windows 实现：JSON 设置、网络/DNS 操作、启动项注册表集成、单实例保护和托盘图标渲染。 |
| `PingTray.Presentation` | `net10.0` | 与 UI 框架无关的 ViewModel 和托盘展示状态。 |
| `PingTray.App` | `net10.0-windows` | WPF 宿主、托盘菜单、设置窗口和应用启动装配。 |
| `PingTray.Core.Tests` / `PingTray.Platform.Tests` / `PingTray.Presentation.Tests` | | xUnit 测试项目。 |

依赖方向保持单向：

```text
PingTray.App -> PingTray.Platform
PingTray.App -> PingTray.Presentation -> PingTray.Core
PingTray.App -> PingTray.Core
```

`Core` 和 `Presentation` 不引用 Windows 或 WPF。平台相关行为通过
`ISettingsService`、`INetworkService`、`IStartupService` 等接口访问。

## 后续迁移到 WinUI 3

项目已经按可替换 UI 宿主的方式组织，后续可以在不重写业务逻辑的情况下替换 WPF 外壳。

1. 新增 `PingTray.App.WinUI` 项目。
2. 原样引用 `PingTray.Core`、`PingTray.Platform` 和 `PingTray.Presentation`。
3. 复用 `TrayViewModel` 和 `PreferencesViewModel`。
4. 用 WinUI XAML 重建界面。
5. 将 `H.NotifyIcon.Wpf` 替换为 WinUI 的托盘集成。

## 故障排查

### 托盘图标没有出现

- 检查 Windows 隐藏托盘图标区域。
- 确认没有运行多个 PingTray 实例。
- 重新启动应用。

### DNS 修改失败

- 确认已允许 UAC 提示。
- 确认活动网络接口已连接。
- 检查安全软件是否拦截 `netsh`。

### 结果波动较大

- 使用可靠的目标 URL。
- 设置合理的 Ping 间隔，例如 5-10 秒。
- 想要最少后台流量时使用被动丢包模式。
- 只有需要更快丢包采样时才使用主动模式。

## 安全与隐私

- PingTray 将设置本地保存在 `%APPDATA%`。
- PingTray 不收集遥测或浏览历史。
- PingTray 只会访问配置的目标主机进行探测。
- DNS 修改是显式用户操作，并需要 Windows 管理员确认。

## 致谢与许可

PingTray 基于原项目 [jedisct1/pingbar](https://github.com/jedisct1/pingbar)
的思路和功能设计实现。原 PingBar 项目使用 MIT License 发布；如果分发基于 PingBar
代码衍生的内容，请保留适用的上游许可和版权声明。

## 与 macOS 原版的对应关系

| macOS / Swift / AppKit | Windows / .NET / WPF |
|---|---|
| `NSStatusItem` / `NSMenu` | `H.NotifyIcon` `TaskbarIcon` / `ContextMenu` |
| `URLSession` HEAD 请求 | `HttpClient.SendAsync` |
| `Timer` | `PeriodicTimer` |
| 生命周期 generation 计数 | `CancellationTokenSource` |
| `DispatchGroup` 并发探测 | `Task.WhenAll` |
| `NSBezierPath` 图标绘制 | GDI+ `Graphics` |
| `UserDefaults` | `%APPDATA%` 中的 JSON 设置 |
| `networksetup` + `osascript` | `netsh` + UAC 提权 |
| `getifaddrs` / `resolv.conf` / `netstat` | `System.Net.NetworkInformation` + Windows IP Helper 路由表 |
| LaunchAgent plist | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| `NSWorkspace` 睡眠/唤醒事件 | `SystemEvents.PowerModeChanged` |

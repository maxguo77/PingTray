# PingTray for Windows

[简体中文](README.zh-CN.md)

PingTray is a native Windows implementation of
[jedisct1/pingbar](https://github.com/jedisct1/pingbar). The original PingBar
project is a lightweight macOS menu-bar network monitoring tool; this project
brings the same core experience to the Windows tray: real-time latency, packet
loss, active network interfaces, DNS resolvers, captive-portal state, and
one-click DNS switching from the tray menu.

## Screenshots

<img src="docs/images/tray-menu-zh-CN.png" alt="PingTray tray menu" width="560">

<img src="docs/images/preferences-zh-CN.png" alt="PingTray preferences window" width="640">

## Relationship to PingBar

PingTray's feature design references the original
[jedisct1/pingbar](https://github.com/jedisct1/pingbar) project. PingBar is a
Swift/AppKit macOS menu-bar app; this repository targets Windows and uses .NET,
WPF, and Windows networking APIs to reimplement a similar network monitoring and
DNS management experience.

This repository is not PingBar's upstream macOS repository. For macOS releases,
Homebrew installation, and Swift/AppKit issues, use the original PingBar
repository. For Windows tray behavior, Windows DNS switching, WPF UI, and .NET
build issues, use this repository.

## Windows Adaptations and Improvements

- Native Windows tray app using WPF and `H.NotifyIcon.Wpf`.
- .NET 10 solution split into Core, Platform, Presentation, and App projects.
- UI-independent ViewModels so the WPF host can later be replaced with WinUI 3.
- English and Simplified Chinese localization, with automatic Windows-language
  detection and manual override.
- Windows DNS switching through elevated `netsh`, with UAC prompts only when
  DNS changes are requested.
- Windows startup integration through the current user's `Run` registry key.
- JSON settings under `%APPDATA%\PingTray\settings.json`.
- Windows network-interface and DNS discovery through
  `System.Net.NetworkInformation` and Windows routing APIs.
- Single-instance Windows app behavior.
- xUnit test coverage across core logic, platform services, and presentation
  state.

## Features

- Live network status: probes a configurable HTTP/HTTPS target and shows latency
  and packet-loss state in one tray icon.
- Historical ping graph: shows recent latency as a sparkline with average,
  median, minimum, and maximum statistics.
- Packet-loss monitoring: uses the regular probe stream in passive mode or
  additional configurable bursts in active mode.
- Network interface information: shows active interfaces and local IP addresses.
- DNS resolver display: shows current DNS resolvers for the default route.
- DNS management: switch between System Default, dnscrypt-proxy, Cloudflare,
  Google, Quad9, 114DNS, and an optional custom DNS server.
- Captive-portal handling: detects login pages and can temporarily revert DNS to
  system default, then restore your custom DNS after recovery.
- Preferences window: configure probe intervals, thresholds, packet-loss mode,
  DNS behavior, language, and launch-at-login.
- Lightweight native app: no Electron, no Python runtime, and no background
  service.

## Requirements

- Windows 10 or Windows 11.
- Administrator approval for DNS changes.

PingTray can monitor network state without elevation. Elevation is only needed
when you choose a DNS option, because Windows DNS configuration is applied with
`netsh`.

The release packages are self-contained. You do not need to install the .NET SDK
when using the zip files from GitHub Releases. The .NET 10 SDK is only required
when building from source.

## Download and Install

Download one of the zip files from the
[latest GitHub Release](../../releases/latest):

| File | Use this for |
|---|---|
| `PingTray-v0.1.0-win-x64.zip` | Most Windows 10/11 PCs with Intel or AMD 64-bit CPUs. |
| `PingTray-v0.1.0-win-arm64.zip` | Windows on Arm devices, such as Snapdragon-based laptops. |
| `PingTray-v0.1.0-win-x86.zip` | 32-bit Windows installations. Use only if you specifically need x86. |

To run PingTray:

1. Download the zip file that matches your Windows architecture.
2. Extract the zip to a folder you control, such as `C:\Tools\PingTray` or a
   folder under your user profile.
3. Run `PingTray.exe`.
4. Find the PingTray icon in the Windows notification area. It may first appear
   under the hidden tray-icons menu.
5. Open **Preferences…** from the tray menu to adjust the target host, ping
   interval, packet-loss mode, DNS behavior, language, and launch-at-login.

If Windows SmartScreen warns that the app is from an unknown publisher, choose
**More info** and then **Run anyway** only if the zip came from this repository's
GitHub Releases page.

For updates, download the newer zip from GitHub Releases, quit PingTray, replace
the old extracted folder, and start `PingTray.exe` again. Your settings remain
in `%APPDATA%\PingTray\settings.json`.

## Build and Run

```sh
dotnet build PingTray.slnx
dotnet test PingTray.slnx
dotnet run --project PingTray.App/PingTray.App.csproj
```

To publish a local release build:

```sh
dotnet publish PingTray.App/PingTray.App.csproj -c Release
```

Application settings are stored at:

```text
%APPDATA%\PingTray\settings.json
```

## Usage

1. Launch PingTray.
2. Find the tray icon in the Windows notification area.
3. Click the icon to view latency, packet loss, network interfaces, DNS status,
   and DNS actions.
4. Open **Preferences…** to customize monitoring and DNS behavior.

The default target host is:

```text
https://www.google.com
```

## Menu Overview

- Network status: current latency and connection state.
- Trend: sparkline for recent latency samples.
- Statistics: average, median, minimum, and maximum latency.
- Packet loss: current loss percentage, mode, and collection progress.
- Network interfaces: active local addresses and adapter names.
- DNS: current resolver summary and one-click DNS switching.
- Preferences: all configurable app settings.

## DNS Management

PingTray provides one-click DNS switching for the default network interface:

- System Default: use the network's default DNS configuration.
- dnscrypt-proxy (`127.0.0.1`): use a local encrypted DNS proxy.
- Cloudflare (`1.1.1.1`).
- Google (`8.8.8.8`).
- Quad9 (`9.9.9.9`).
- 114DNS (`114.114.114.114`).
- Custom DNS: optional user-defined IP address, with an optional display name.

DNS changes require administrator approval and may trigger a Windows UAC prompt.

## Configuration

| Setting | Description | Default |
|---|---|---|
| Ping interval | How often to probe the target, in seconds. | `5.0` |
| Target host | HTTP/HTTPS URL to probe. | `https://www.google.com` |
| High ping threshold | Latency threshold for warning state, in milliseconds. | `200` |
| Custom DNS | Optional DNS server, with optional display name. | Empty |
| Packet-loss mode | Use passive main probes or active burst probes. | `Passive` |
| Active probe interval | How often active packet-loss bursts run. | `30.0` |
| Active burst size | Number of HEAD requests per active burst. | `5` |
| Packet-loss window | Number of recent results used for loss calculation. | `50` |
| Loss warning threshold | Packet-loss percentage for warning state. | `3.0` |
| Loss bad threshold | Packet-loss percentage for bad state. | `10.0` |
| Show network interfaces | Show active interfaces in the tray menu. | `true` |
| DNS auto-revert | Revert DNS to system default when the network is unreachable. | `false` |
| Restore custom DNS | Restore custom DNS after network recovery. | `false` |
| Language | Automatic, English, or Simplified Chinese. | `Automatic` |
| Launch at login | Start PingTray when the user signs in. | `false` |

## Status Icon

The tray icon combines latency and packet-loss state:

| Element | State | Meaning |
|---|---|---|
| Center fill | Green, yellow, orange, red | Increasing latency severity. |
| Center fill | Purple | Captive portal detected. |
| Center fill | Dark gray | Network unavailable. |
| Outer ring | Green | Packet loss below warning threshold. |
| Outer ring | Yellow | Packet loss above warning threshold. |
| Outer ring | Red | Packet loss above bad threshold. |
| Outer ring | Gray | Still collecting enough packet-loss samples. |

## Packet-Loss Modes

- Passive: uses only the normal scheduled probe results. This adds no extra
  traffic.
- Active: runs additional HEAD request bursts to the same host for faster or
  denser packet-loss sampling.

Captive-portal detections are excluded from packet-loss accounting.

## Captive-Portal Handling

When enabled, PingTray can:

1. Detect captive portals such as hotel, airport, or office Wi-Fi login pages.
2. Revert custom DNS to system default so the portal can load.
3. Restore custom DNS after the network recovers.

## Architecture

| Project | Target | Role |
|---|---|---|
| `PingTray.Core` | `net10.0` | Business logic with no OS/UI dependency: models, `PingManager`, `LossTracker`, `DnsAutoRevertController`, formatting, colors, and service interfaces. |
| `PingTray.Platform` | `net10.0-windows` | Windows implementations: JSON settings, network/DNS operations, startup registry integration, single-instance guard, and tray icon rendering. |
| `PingTray.Presentation` | `net10.0` | UI-framework-neutral ViewModels and tray presentation state. |
| `PingTray.App` | `net10.0-windows` | WPF host, tray menu, preferences window, and application startup wiring. |
| `PingTray.Core.Tests` / `PingTray.Platform.Tests` / `PingTray.Presentation.Tests` | | xUnit test projects. |

Dependencies flow in one direction:

```text
PingTray.App -> PingTray.Platform
PingTray.App -> PingTray.Presentation -> PingTray.Core
PingTray.App -> PingTray.Core
```

`Core` and `Presentation` do not reference Windows or WPF. Platform-specific
behavior is accessed through interfaces such as `ISettingsService`,
`INetworkService`, and `IStartupService`.

## WinUI 3 Migration Path

The project is structured so the WPF shell can be replaced later without
rewriting the business logic.

1. Add a `PingTray.App.WinUI` project.
2. Reference `PingTray.Core`, `PingTray.Platform`, and `PingTray.Presentation`
   unchanged.
3. Reuse `TrayViewModel` and `PreferencesViewModel`.
4. Rebuild the views in WinUI XAML.
5. Replace `H.NotifyIcon.Wpf` with the WinUI tray integration.

## Troubleshooting

### Tray icon does not appear

- Check the Windows hidden tray icons area.
- Make sure only one PingTray instance is running.
- Relaunch the app.

### DNS changes fail

- Approve the UAC prompt.
- Make sure the active network interface is connected.
- Check whether endpoint security software blocks `netsh`.

### Results look unstable

- Use a reliable target URL.
- Keep the ping interval reasonable, such as 5-10 seconds.
- Use passive packet-loss mode for minimal background traffic.
- Use active mode only when faster packet-loss sampling is needed.

## Security and Privacy

- PingTray stores settings locally in `%APPDATA%`.
- PingTray does not collect telemetry or browsing history.
- PingTray only contacts the configured target host for probes.
- DNS changes are explicit user actions and require Windows administrator
  approval.

## Acknowledgements and License

PingTray is based on the ideas and feature design of the original
[jedisct1/pingbar](https://github.com/jedisct1/pingbar) project. The original
PingBar project is released under the MIT License. If you redistribute content
derived from PingBar code, keep the applicable upstream license and copyright
notices.

## Mapping from the macOS Original

| macOS / Swift / AppKit | Windows / .NET / WPF |
|---|---|
| `NSStatusItem` / `NSMenu` | `H.NotifyIcon` `TaskbarIcon` / `ContextMenu` |
| `URLSession` HEAD request | `HttpClient.SendAsync` |
| `Timer` | `PeriodicTimer` |
| Lifecycle generation counter | `CancellationTokenSource` |
| `DispatchGroup` burst | `Task.WhenAll` |
| `NSBezierPath` icon drawing | GDI+ `Graphics` |
| `UserDefaults` | JSON settings in `%APPDATA%` |
| `networksetup` + `osascript` | `netsh` + UAC elevation |
| `getifaddrs` / `resolv.conf` / `netstat` | `System.Net.NetworkInformation` + Windows IP Helper routing table |
| LaunchAgent plist | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| `NSWorkspace` sleep/wake events | `SystemEvents.PowerModeChanged` |

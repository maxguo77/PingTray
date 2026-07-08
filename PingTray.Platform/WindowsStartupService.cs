using System.Runtime.Versioning;
using Microsoft.Win32;
using PingTray.Core.Abstractions;
using PingTray.Core.Localization;

namespace PingTray.Platform;

/// <summary>
/// Implements launch-at-login via the per-user Run registry key. Replaces the
/// macOS LaunchAgent plist (LaunchAgentManager.swift). Requires no elevation.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsStartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PingTray";

    private readonly string _executablePath;

    public WindowsStartupService(string? executablePath = null)
    {
        _executablePath = executablePath
            ?? Environment.ProcessPath
            ?? throw new InvalidOperationException(AppStrings.UnableDetermineExecutablePath);
    }

    public void SetLaunchAtLogin(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

        if (enabled)
        {
            key.SetValue(ValueName, $"\"{_executablePath}\"");
        }
        else if (key.GetValue(ValueName) is not null)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    public bool IsLaunchAtLoginEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is not null;
    }
}

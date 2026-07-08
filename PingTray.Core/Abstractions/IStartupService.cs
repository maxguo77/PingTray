namespace PingTray.Core.Abstractions;

/// <summary>
/// Controls whether the app launches at login. macOS used a LaunchAgent plist;
/// Windows uses the HKCU Run registry key.
/// </summary>
public interface IStartupService
{
    /// <summary>Enables or disables launch-at-login.</summary>
    void SetLaunchAtLogin(bool enabled);

    /// <summary>Whether launch-at-login is currently enabled.</summary>
    bool IsLaunchAtLoginEnabled();
}

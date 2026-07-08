using System.Net.Http;
using System.Windows;
using Microsoft.Win32;
using PingTray.Core.Abstractions;
using PingTray.Core.Localization;
using PingTray.Core.Services;
using PingTray.Platform;
using PingTray.Presentation.ViewModels;

namespace PingTray.App;

/// <summary>
/// Application composition root. Wires the Core engine to the Platform services
/// and the WPF tray UI, with no startup window (this is a tray-only app).
/// </summary>
public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\PingTray.SingleInstance";

    private SingleInstanceGuard? _singleInstanceGuard;
    private HttpClient? _http;
    private PingManager? _pingManager;
    private TrayHost? _trayHost;
    private TrayViewModel? _trayViewModel;
    private ISettingsService? _settings;
    private IStartupService? _startup;
    private PreferencesWindow? _preferencesWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceGuard = new SingleInstanceGuard(SingleInstanceMutexName);
        if (!_singleInstanceGuard.IsPrimary)
        {
            _singleInstanceGuard.Dispose();
            _singleInstanceGuard = null;
            Shutdown();
            return;
        }

        // --- Compose dependencies (Platform implementations + Core engine) ---
        _settings = new WindowsSettingsService();
        LocalizationService.Apply(_settings.Load().Language);
        var network = new WindowsNetworkService();
        _startup = new WindowsStartupService();
        _http = new HttpClient();
        _pingManager = new PingManager(_http, _settings);
        var dnsRevert = new DnsAutoRevertController(network, _settings);
        var iconRenderer = new TrayIconRenderer();

        _trayViewModel = new TrayViewModel(
            _pingManager,
            _settings,
            network,
            dnsRevert,
            action => Dispatcher.Invoke(action));
        _trayViewModel.PreferencesRequested += ShowPreferences;
        _trayViewModel.QuitRequested += () => Shutdown();

        _trayHost = new TrayHost(_trayViewModel, iconRenderer);

        _pingManager.Start();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        switch (e.Mode)
        {
            case PowerModes.Suspend:
                _pingManager?.Stop();
                break;
            case PowerModes.Resume:
                _pingManager?.Start();
                break;
        }
    }

    private void ShowPreferences()
    {
        if (_preferencesWindow is { IsLoaded: true })
        {
            _preferencesWindow.Activate();
            return;
        }

        var vm = new PreferencesViewModel(_settings!);
        _preferencesWindow = new PreferencesWindow { ViewModel = vm };
        _preferencesWindow.Closed += (_, _) => _preferencesWindow = null;
        vm.Saved += () =>
        {
            LocalizationService.Apply(_settings!.Load().Language);
            _pingManager?.ReloadSettings();
            _startup?.SetLaunchAtLogin(_settings!.Load().LaunchAtLogin);
            _trayViewModel?.RefreshLocalization();
            _preferencesWindow?.Close();
        };
        _preferencesWindow.Show();
        _preferencesWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _pingManager?.Dispose();
        _trayHost?.Dispose();
        _trayViewModel?.Dispose();
        _http?.Dispose();
        _singleInstanceGuard?.Dispose();
        _singleInstanceGuard = null;
        base.OnExit(e);
    }
}

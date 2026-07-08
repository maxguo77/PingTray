using CommunityToolkit.Mvvm.ComponentModel;
using PingTray.Core.Abstractions;
using PingTray.Core.Formatting;
using PingTray.Core.Localization;
using PingTray.Core.Models;
using PingTray.Core.Services;

namespace PingTray.Presentation.ViewModels;

/// <summary>
/// Platform-neutral presentation state for the tray icon and context menu.
/// UI dispatching is injected so the same ViewModel can be consumed by WPF or
/// WinUI without referencing either framework.
/// </summary>
public sealed partial class TrayViewModel : ObservableObject, IDisposable
{
    private readonly PingManager _pingManager;
    private readonly ISettingsService _settings;
    private readonly INetworkService _network;
    private readonly DnsAutoRevertController _dnsRevert;
    private readonly Action<Action> _dispatch;
    private readonly object _menuSnapshotGate = new();

    [ObservableProperty] private string _headlineText = AppStrings.Checking;
    [ObservableProperty] private string _trendText = "";
    [ObservableProperty] private bool _trendVisible;
    [ObservableProperty] private string _statsText = "";
    [ObservableProperty] private bool _statsVisible;
    [ObservableProperty] private string _lossText = "";
    [ObservableProperty] private bool _lossVisible;
    [ObservableProperty] private string _toolTipText = "PingTray";
    [ObservableProperty]
    private TrayIconState _iconState = new(null, LossLevel.Good, PingStatus.Bad, false);

    private int? _latestLatencyMs;
    private PingStatus _latestStatus = PingStatus.Bad;
    private PingResult? _latestResult;
    private MenuSnapshot _menuSnapshot;
    private int _menuSnapshotRefreshInProgress;

    public event Action? PreferencesRequested;
    public event Action? QuitRequested;
    public event Action? MenuSnapshotChanged;
    public event Action<string, string>? ErrorRaised;

    public TrayViewModel(
        PingManager pingManager,
        ISettingsService settings,
        INetworkService network,
        DnsAutoRevertController dnsRevert,
        Action<Action> dispatch)
    {
        _pingManager = pingManager;
        _settings = settings;
        _network = network;
        _dnsRevert = dnsRevert;
        _dispatch = dispatch;

        _pingManager.PingResultReceived += OnPingResult;
        _pingManager.PacketLossUpdated += OnPacketLossUpdated;

        _menuSnapshot = BuildMenuSnapshot(readNetworkState: false);
        RefreshMenuSnapshot();
        RefreshLoss();
    }

    private void OnPingResult(PingResult result)
    {
        _dispatch(() =>
        {
            _latestStatus = result.Status;
            _latestLatencyMs = result.LatencyMs;
            _latestResult = result;

            var dnsResult = _dnsRevert.HandleStatus(result.Status);
            if (dnsResult is { Success: false } failure)
            {
                ErrorRaised?.Invoke(AppStrings.FailedChangeDnsTitle, failure.Message);
            }

            HeadlineText = FormatHeadline(result);
            UpdateGraphAndStats();
            RefreshLoss();
        });
    }

    private void OnPacketLossUpdated()
    {
        _dispatch(RefreshLoss);
    }

    /// <summary>Re-reads presentation state after settings change.</summary>
    public void RefreshAll()
    {
        lock (_menuSnapshotGate)
        {
            _menuSnapshot = BuildMenuSnapshot(readNetworkState: false);
        }
        RefreshMenuSnapshot();
        RefreshLocalization();
    }

    /// <summary>Regenerates every user-facing string using the effective language.</summary>
    public void RefreshLocalization()
    {
        HeadlineText = _latestResult is { } result
            ? FormatHeadline(result)
            : AppStrings.Checking;
        UpdateGraphAndStats();
        RefreshLoss();
    }

    private void UpdateGraphAndStats()
    {
        var pings = _pingManager.GetRecentPings();
        if (pings.Count == 0)
        {
            TrendText = "";
            TrendVisible = false;
            StatsText = "";
            StatsVisible = false;
            return;
        }

        TrendText = StatsFormatter.GraphTitle(pings);
        TrendVisible = true;
        StatsText = StatsFormatter.StatsTitle(pings);
        StatsVisible = true;
    }

    private void RefreshLoss()
    {
        var snap = _pingManager.GetLossSnapshot();
        LossText = StatsFormatter.PacketLossTitle(
            snap.LossPercent,
            _pingManager.CurrentMode.DisplayName(),
            snap.SampleCount,
            _pingManager.PacketLossWindowSize,
            snap.HasEnoughSamples);
        LossVisible = LossText.Length > 0;
        UpdateTooltip(snap);
        IconState = new TrayIconState(
            _latestLatencyMs,
            snap.Level,
            _latestStatus,
            snap.HasEnoughSamples);
    }

    private void UpdateTooltip(LossSnapshot snap)
    {
        string pingText = _latestLatencyMs is { } ms
            ? AppStrings.Format("LatencyValue", ms)
            : _latestStatus == PingStatus.CaptivePortal ? AppStrings.CaptivePortal : AppStrings.Unavailable;
        string lossText = snap.HasEnoughSamples
            ? $"{snap.LossPercent.ToString("0.0", LocalizationService.EffectiveCulture)}%"
            : AppStrings.Collecting;
        ToolTipText = AppStrings.Format("PingTooltip", pingText, lossText);
    }

    public bool ShouldShowInterfaces => GetMenuSnapshot().ShouldShowInterfaces;

    public IReadOnlyList<string> GetInterfaceRows() =>
        GetMenuSnapshot().InterfaceRows;

    public string GetDnsSummary() =>
        GetMenuSnapshot().DnsSummary;

    public IReadOnlyList<DnsCatalog.DnsOption> GetDnsOptions() =>
        GetMenuSnapshot().DnsOptions;

    public void RefreshMenuSnapshot()
    {
        if (Interlocked.Exchange(ref _menuSnapshotRefreshInProgress, 1) == 1)
        {
            return;
        }

        _ = RefreshMenuSnapshotAsync();
    }

    private async Task RefreshMenuSnapshotAsync()
    {
        try
        {
            var snapshot = await Task.Run(() => BuildMenuSnapshot(readNetworkState: true))
                .ConfigureAwait(false);
            lock (_menuSnapshotGate)
            {
                _menuSnapshot = snapshot;
            }

            _dispatch(() => MenuSnapshotChanged?.Invoke());
        }
        catch
        {
            // Keep the previous snapshot; menu rendering must never block or fail
            // because Windows network state is transient.
        }
        finally
        {
            Interlocked.Exchange(ref _menuSnapshotRefreshInProgress, 0);
        }
    }

    private MenuSnapshot GetMenuSnapshot()
    {
        lock (_menuSnapshotGate)
        {
            return _menuSnapshot;
        }
    }

    private MenuSnapshot BuildMenuSnapshot(bool readNetworkState)
    {
        var settings = _settings.Load();
        var interfaceRows = Array.Empty<string>();
        var resolvers = Array.Empty<string>();

        if (readNetworkState)
        {
            if (settings.ShowNetworkInterfaces)
            {
                interfaceRows = _network.GetLocalInterfaceAddresses()
                    .Select(i => $"🌐 {i.Name}: {i.IpAddress}")
                    .ToArray();
            }

            resolvers = _network.GetCurrentDnsResolvers().ToArray();
        }

        return new MenuSnapshot(
            settings.ShowNetworkInterfaces,
            interfaceRows,
            StatsFormatter.CurrentDnsSummary(resolvers, settings.CustomDnsServer),
            DnsCatalog.BuildMenuOptions(settings.CustomDnsServer));
    }

    /// <summary>Applies a DNS choice and persists it only after the OS change succeeds.</summary>
    public void ApplyDns(string? address)
    {
        var iface = _network.GetDefaultInterfaceName();
        if (iface is null)
        {
            ErrorRaised?.Invoke(AppStrings.FailedChangeDnsTitle, AppStrings.NoActiveNetworkInterface);
            return;
        }

        var dnsArg = address ?? INetworkService.SystemDefault;
        var result = _network.SetDns(iface, dnsArg);
        if (!result.Success)
        {
            ErrorRaised?.Invoke(AppStrings.FailedChangeDnsTitle, result.Message);
            return;
        }

        var settings = _settings.Load();
        settings.LastCustomDns = dnsArg != INetworkService.SystemDefault ? dnsArg : "";
        _settings.Save(settings);
    }

    public void ShowPreferences() => PreferencesRequested?.Invoke();
    public void Quit() => QuitRequested?.Invoke();

    private static string FormatHeadline(PingResult result)
    {
        if (result.LatencyMs is { } latencyMs)
        {
            return AppStrings.Format("PingHeadline", latencyMs);
        }

        if (result.Status == PingStatus.CaptivePortal)
        {
            return AppStrings.CaptivePortalDetected;
        }

        return AppStrings.Format("NoNetwork", result.OutageDurationSeconds ?? 0);
    }

    public void Dispose()
    {
        _pingManager.PingResultReceived -= OnPingResult;
        _pingManager.PacketLossUpdated -= OnPacketLossUpdated;
    }

    private readonly record struct MenuSnapshot(
        bool ShouldShowInterfaces,
        IReadOnlyList<string> InterfaceRows,
        string DnsSummary,
        IReadOnlyList<DnsCatalog.DnsOption> DnsOptions);
}

using System.Diagnostics;
using System.Net;
using PingTray.Core.Abstractions;
using PingTray.Core.Models;
using PingTray.Core.Localization;

namespace PingTray.Core.Services;

/// <summary>Atomic snapshot of the loss tracker state for cross-thread UI reads.</summary>
public readonly record struct LossSnapshot(
    double LossPercent,
    LossLevel Level,
    int SampleCount,
    bool HasEnoughSamples);

/// <summary>
/// Core networking engine. Port of PingManager.swift.
///
/// Measures latency with HTTP HEAD requests, detects captive portals, and feeds
/// a <see cref="LossTracker"/> in either passive (every ping) or active (periodic
/// concurrent burst) mode.
///
/// Differences from the Swift original, all idiomatic to .NET:
/// <list type="bullet">
/// <item>The lifecycle "generation" counter is replaced by a
///   <see cref="CancellationTokenSource"/> recreated on every <see cref="Start"/>.</item>
/// <item>Timers are <see cref="PeriodicTimer"/> driving async loops.</item>
/// <item>The active burst uses <see cref="Task.WhenAll(System.Threading.Tasks.Task[])"/>
///   instead of a DispatchGroup.</item>
/// <item><see cref="HttpClient"/> is injected so the ping logic is unit-testable
///   with a fake message handler.</item>
/// </list>
///
/// Events may be raised on background threads; the UI layer is responsible for
/// marshalling them onto its dispatcher.
/// </summary>
public sealed class PingManager : IDisposable
{
    private const int ProbeTimeoutSeconds = 3;
    private const int MaxRecentPings = 30;
    private static readonly Uri CaptiveProbeUrl = new("http://www.gstatic.com/generate_204");

    private readonly HttpClient _http;
    private readonly ISettingsService _settings;
    private readonly object _gate = new();

    private CancellationTokenSource? _cts;
    private Task? _mainLoop;
    private Task? _burstLoop;

    private Uri _url = new(AppSettings.DefaultPingHost);
    private double _interval = 5.0;
    private int _highPingThreshold = 200;
    private PacketLossMode _mode = PacketLossMode.Passive;
    private int _windowSize = 50;
    private double _probeInterval = 30.0;
    private int _burstSize = 5;

    private readonly List<int> _recentPings = new();
    private DateTime? _lastPingFailedAt;
    private PingStatus _latestMainStatus = PingStatus.Bad;
    private bool _isActiveBurstInFlight;

    /// <summary>Packet loss calculator. Exposed primarily for tests; the UI should
    /// use <see cref="GetLossSnapshot"/> for thread-safe reads.</summary>
    public LossTracker LossTracker { get; } = new();

    /// <summary>Raised after each latency probe completes.</summary>
    public event Action<PingResult>? PingResultReceived;

    /// <summary>Raised after an active burst updates the loss window.</summary>
    public event Action? PacketLossUpdated;

    public PingManager(HttpClient http, ISettingsService settings)
    {
        _http = http;
        _settings = settings;
        ReloadSettings(restartIfRunning: false);
    }

    public PacketLossMode CurrentMode
    {
        get { lock (_gate) { return _mode; } }
    }

    public int PacketLossWindowSize
    {
        get { lock (_gate) { return _windowSize; } }
    }

    public int HighPingThreshold
    {
        get { lock (_gate) { return _highPingThreshold; } }
        set { lock (_gate) { _highPingThreshold = Math.Max(1, value); } }
    }

    public string CurrentHost
    {
        get { lock (_gate) { return string.IsNullOrEmpty(_url.Host) ? _url.ToString() : _url.Host; } }
    }

    /// <summary>Snapshot copy of the recent ping history (oldest first).</summary>
    public IReadOnlyList<int> GetRecentPings()
    {
        lock (_gate) { return _recentPings.ToArray(); }
    }

    /// <summary>Atomic snapshot of the current loss state.</summary>
    public LossSnapshot GetLossSnapshot()
    {
        lock (_gate)
        {
            return new LossSnapshot(
                LossTracker.LossPercent,
                LossTracker.Level,
                LossTracker.SampleCount,
                LossTracker.HasEnoughSamples);
        }
    }

    /// <summary>Starts (or restarts) the ping and, in active mode, burst loops.</summary>
    public void Start()
    {
        Stop();

        CancellationTokenSource cts;
        double interval, probeInterval;
        PacketLossMode mode;
        lock (_gate)
        {
            cts = new CancellationTokenSource();
            _cts = cts;
            interval = _interval;
            probeInterval = _probeInterval;
            mode = _mode;
        }

        var token = cts.Token;
        _mainLoop = Task.Run(() => RunMainLoopAsync(interval, token), token);
        if (mode == PacketLossMode.Active)
        {
            _burstLoop = Task.Run(() => RunBurstLoopAsync(probeInterval, token), token);
        }
    }

    /// <summary>Cancels all in-flight work. Safe to call repeatedly.</summary>
    public void Stop()
    {
        CancellationTokenSource? cts;
        lock (_gate)
        {
            cts = _cts;
            _cts = null;
            _isActiveBurstInFlight = false;
        }

        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }

        _mainLoop = null;
        _burstLoop = null;
    }

    /// <summary>
    /// Reloads settings from the store, clamps and applies them, resetting the
    /// loss tracker if the measurement mode changed. Restarts the loops if they
    /// were running. Port of reloadSettingsFromDefaults.
    /// </summary>
    public void ReloadSettings(bool restartIfRunning = true)
    {
        var settings = _settings.Load().Clamped();

        bool wasRunning;
        bool modeChanged;
        lock (_gate)
        {
            wasRunning = _cts is not null;
            var previousMode = _mode;

            _url = ParseUrl(settings.PingHost);
            _interval = settings.PingInterval;
            _highPingThreshold = settings.HighPingThreshold;
            _mode = settings.PacketLossMode;
            _windowSize = settings.PacketLossWindowSize;
            _probeInterval = settings.PacketLossProbeInterval;
            _burstSize = settings.PacketLossBurstSize;

            LossTracker.UpdateConfiguration(new LossTracker.Configuration(
                settings.PacketLossWindowSize,
                settings.PacketLossWarningThreshold,
                settings.PacketLossBadThreshold));

            modeChanged = previousMode != _mode;
            if (modeChanged)
            {
                LossTracker.Reset();
            }
        }

        if (modeChanged)
        {
            PacketLossUpdated?.Invoke();
        }

        if (restartIfRunning && wasRunning)
        {
            Start();
        }
    }

    public void Dispose() => Stop();

    // MARK: - Loops

    private async Task RunMainLoopAsync(double interval, CancellationToken token)
    {
        try
        {
            await PingOnceAsync(token).ConfigureAwait(false);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(interval));
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await PingOnceAsync(token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on Stop().
        }
    }

    private async Task RunBurstLoopAsync(double probeInterval, CancellationToken token)
    {
        try
        {
            await RunActiveBurstAsync(token).ConfigureAwait(false);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(probeInterval));
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await RunActiveBurstAsync(token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on Stop().
        }
    }

    // MARK: - Single ping

    private async Task PingOnceAsync(CancellationToken token)
    {
        Uri url;
        lock (_gate) { url = _url; }

        var (success, latencyMs) = await ProbeAsync(url, captureLatency: true, token).ConfigureAwait(false);
        if (token.IsCancellationRequested)
        {
            return;
        }

        if (success)
        {
            HandleSuccess(latencyMs ?? 0);
        }
        else
        {
            await HandleFailureAsync(token).ConfigureAwait(false);
        }
    }

    private void HandleSuccess(int latencyMs)
    {
        PingResult result;
        lock (_gate)
        {
            _lastPingFailedAt = null;
            _latestMainStatus = latencyMs > _highPingThreshold ? PingStatus.Warning : PingStatus.Good;

            _recentPings.Add(latencyMs);
            var excess = _recentPings.Count - MaxRecentPings;
            if (excess > 0)
            {
                _recentPings.RemoveRange(0, excess);
            }

            result = new PingResult(
                _latestMainStatus,
                AppStrings.Format("PingHeadline", latencyMs),
                latencyMs,
                true,
                true);
            RecordPassiveLoss(result);
        }

        PingResultReceived?.Invoke(result);
    }

    private async Task HandleFailureAsync(CancellationToken token)
    {
        var isCaptive = await DetectCaptivePortalAsync(token).ConfigureAwait(false);
        if (token.IsCancellationRequested)
        {
            return;
        }

        PingResult result;
        lock (_gate)
        {
            if (isCaptive)
            {
                _latestMainStatus = PingStatus.CaptivePortal;
                result = new PingResult(
                    PingStatus.CaptivePortal,
                    AppStrings.CaptivePortalDetected,
                    null,
                    false,
                    false);
            }
            else
            {
                _latestMainStatus = PingStatus.Bad;
                _lastPingFailedAt ??= DateTime.UtcNow;
                var downFor = (int)(DateTime.UtcNow - _lastPingFailedAt.Value).TotalSeconds;
                result = new PingResult(
                    PingStatus.Bad,
                    AppStrings.Format("NoNetwork", downFor),
                    null,
                    false,
                    true)
                {
                    OutageDurationSeconds = downFor
                };
            }

            RecordPassiveLoss(result);
        }

        PingResultReceived?.Invoke(result);
    }

    /// <summary>Records a passive-mode result into the loss window. Call under <see cref="_gate"/>.</summary>
    private void RecordPassiveLoss(PingResult result)
    {
        if (_mode != PacketLossMode.Passive)
        {
            return;
        }

        LossTracker.Record(result.Success, result.IsCountable);
    }

    // MARK: - Active burst

    private async Task RunActiveBurstAsync(CancellationToken token)
    {
        int burstSize;
        Uri url;
        lock (_gate)
        {
            if (_mode != PacketLossMode.Active) return;
            if (_latestMainStatus == PingStatus.CaptivePortal) return;
            if (_isActiveBurstInFlight) return;

            _isActiveBurstInFlight = true;
            burstSize = _burstSize;
            url = _url;
        }

        try
        {
            var probes = new Task<(bool Success, int? LatencyMs)>[burstSize];
            for (var i = 0; i < burstSize; i++)
            {
                probes[i] = ProbeAsync(url, captureLatency: false, token);
            }

            var results = await Task.WhenAll(probes).ConfigureAwait(false);
            if (token.IsCancellationRequested)
            {
                return;
            }

            lock (_gate)
            {
                if (_mode != PacketLossMode.Active || _latestMainStatus == PingStatus.CaptivePortal)
                {
                    return;
                }

                foreach (var (ok, _) in results)
                {
                    LossTracker.Record(ok);
                }
            }

            PacketLossUpdated?.Invoke();
        }
        finally
        {
            lock (_gate) { _isActiveBurstInFlight = false; }
        }
    }

    // MARK: - HTTP probes

    private async Task<(bool Success, int? LatencyMs)> ProbeAsync(Uri target, bool captureLatency, CancellationToken token)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(ProbeTimeoutSeconds));

        var stopwatch = captureLatency ? Stopwatch.StartNew() : null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, target);
            using var response = await _http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                .ConfigureAwait(false);

            // Any HTTP response (even 4xx/5xx) counts as success, matching the
            // macOS semantics of "no transport error".
            var latency = stopwatch is null ? (int?)null : (int)stopwatch.ElapsedMilliseconds;
            return (true, latency);
        }
        catch
        {
            return (false, null);
        }
    }

    private async Task<bool> DetectCaptivePortalAsync(CancellationToken token)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(ProbeTimeoutSeconds));

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, CaptiveProbeUrl);
            using var response = await _http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                .ConfigureAwait(false);

            // A non-204 response means an interceptor (captive portal) answered.
            return response.StatusCode != HttpStatusCode.NoContent;
        }
        catch
        {
            // No response at all → genuine outage, not a portal.
            return false;
        }
    }

    private static Uri ParseUrl(string host)
    {
        if (Uri.TryCreate(host, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri;
        }

        return new Uri(AppSettings.DefaultPingHost);
    }
}

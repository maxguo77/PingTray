using PingTray.Core.Abstractions;
using PingTray.Core.Localization;
using PingTray.Core.Models;

namespace PingTray.Core.Services;

/// <summary>
/// Reacts to ping status transitions by optionally reverting DNS to the system
/// default during an outage and restoring the user's custom DNS on recovery.
/// Port of AppDelegate.handleDNSRevert; extracted to Core so the state machine
/// is UI-independent and testable.
///
/// Call <see cref="HandleStatus"/> for every ping result on the UI thread (DNS
/// changes may surface a UAC prompt).
/// </summary>
public sealed class DnsAutoRevertController
{
    private readonly INetworkService _network;
    private readonly ISettingsService _settings;

    private bool _dnsRevertedForOutage;
    private string? _customDnsBeforeOutage;
    private bool _revertAttemptedForOutage;
    private bool _restoreAttemptedForRecovery;

    public DnsAutoRevertController(INetworkService network, ISettingsService settings)
    {
        _network = network;
        _settings = settings;
    }

    /// <summary>
    /// Handles one ping status and returns the DNS operation result when this
    /// status caused an operation. A null result means no operation was needed.
    /// Failed operations leave the state unchanged and are attempted at most
    /// once per outage/recovery transition, avoiding repeated UAC prompts.
    /// </summary>
    public DnsChangeResult? HandleStatus(PingStatus status)
    {
        var settings = _settings.Load();

        return status switch
        {
            PingStatus.Good or PingStatus.Warning => HandleRecovery(settings),
            PingStatus.Bad => HandleOutage(settings),
            PingStatus.CaptivePortal => null,
            _ => null
        };
    }

    private DnsChangeResult? HandleRecovery(AppSettings settings)
    {
        _revertAttemptedForOutage = false;

        if (!_dnsRevertedForOutage ||
             !settings.RestoreCustomDnsAfterCaptive ||
             _customDnsBeforeOutage is null ||
            _customDnsBeforeOutage == INetworkService.SystemDefault)
        {
            _dnsRevertedForOutage = false;
            _customDnsBeforeOutage = null;
            _restoreAttemptedForRecovery = false;
            return null;
        }

        if (_restoreAttemptedForRecovery)
        {
            return null;
        }

        _restoreAttemptedForRecovery = true;
        var iface = _network.GetDefaultInterfaceName();
        if (iface is null)
        {
            return new DnsChangeResult(false, AppStrings.NoActiveNetworkInterface);
        }

        var result = _network.SetDns(iface, _customDnsBeforeOutage);
        if (result.Success)
        {
            _dnsRevertedForOutage = false;
            _customDnsBeforeOutage = null;
            _restoreAttemptedForRecovery = false;
        }

        return result;
    }

    private DnsChangeResult? HandleOutage(AppSettings settings)
    {
        _restoreAttemptedForRecovery = false;

        if (!settings.RevertDnsOnCaptivePortal ||
            _dnsRevertedForOutage ||
            _revertAttemptedForOutage)
        {
            return null;
        }

        _revertAttemptedForOutage = true;
        var iface = _network.GetDefaultInterfaceName();
        if (iface is null)
        {
            return new DnsChangeResult(false, AppStrings.NoActiveNetworkInterface);
        }

        var lastCustom = settings.LastCustomDns;
        var customDnsBeforeOutage =
            !string.IsNullOrEmpty(lastCustom) && lastCustom != INetworkService.SystemDefault
                ? lastCustom
                : null;

        var result = _network.SetDns(iface, INetworkService.SystemDefault);
        if (result.Success)
        {
            _customDnsBeforeOutage = customDnsBeforeOutage;
            _dnsRevertedForOutage = true;
        }

        return result;
    }
}

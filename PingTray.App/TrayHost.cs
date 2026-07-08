using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using PingTray.Core.Localization;
using PingTray.Core.Models;
using PingTray.Platform;
using PingTray.Presentation.ViewModels;
using DrawingIcon = System.Drawing.Icon;

namespace PingTray.App;

/// <summary>
/// Owns the tray icon (H.NotifyIcon <see cref="TaskbarIcon"/>) and rebuilds its
/// context menu on open, mirroring the macOS menuWillOpen dynamic refresh.
/// This is the view layer; all data comes from <see cref="TrayViewModel"/>.
/// </summary>
public sealed class TrayHost : IDisposable
{
    private readonly TaskbarIcon _taskbarIcon;
    private readonly TrayViewModel _vm;
    private readonly TrayIconRenderer _iconRenderer;
    private DrawingIcon? _currentIcon;
    private bool _isDisposed;
    private bool _menuRebuildQueued;
    private bool _menuRebuildDeferredUntilClosed;

    public TrayHost(TrayViewModel vm, TrayIconRenderer iconRenderer)
    {
        _vm = vm;
        _iconRenderer = iconRenderer;
        _currentIcon = RenderIcon();

        _taskbarIcon = new TaskbarIcon
        {
            ToolTipText = vm.ToolTipText,
            Icon = _currentIcon,
            MenuActivation = PopupActivationMode.LeftOrRightClick,
            NoLeftClickDelay = true,
            ContextMenu = new ContextMenu()
        };
        _taskbarIcon.ContextMenu.Opened += OnContextMenuOpened;
        _taskbarIcon.ContextMenu.Closed += OnContextMenuClosed;

        vm.PropertyChanged += OnViewModelPropertyChanged;
        vm.MenuSnapshotChanged += OnMenuSnapshotChanged;
        vm.ErrorRaised += OnErrorRaised;

        _taskbarIcon.ForceCreate(enablesEfficiencyMode: false);
        RebuildMenu();
    }

    private void OnContextMenuOpened(object sender, RoutedEventArgs e)
    {
        _vm.RefreshMenuSnapshot();
    }

    private void OnContextMenuClosed(object sender, RoutedEventArgs e)
    {
        if (!_menuRebuildDeferredUntilClosed)
        {
            return;
        }

        _menuRebuildDeferredUntilClosed = false;
        QueueMenuRebuild();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrayViewModel.IconState):
                UpdateIcon();
                QueueMenuRebuild();
                break;
            case nameof(TrayViewModel.ToolTipText):
                _taskbarIcon.ToolTipText = _vm.ToolTipText;
                break;
            case nameof(TrayViewModel.HeadlineText):
            case nameof(TrayViewModel.TrendText):
            case nameof(TrayViewModel.TrendVisible):
            case nameof(TrayViewModel.StatsText):
            case nameof(TrayViewModel.StatsVisible):
            case nameof(TrayViewModel.LossText):
            case nameof(TrayViewModel.LossVisible):
                QueueMenuRebuild();
                break;
        }
    }

    private static void OnErrorRaised(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    private void OnMenuSnapshotChanged()
    {
        QueueMenuRebuild();
    }

    private void QueueMenuRebuild()
    {
        if (_isDisposed || _menuRebuildQueued)
        {
            return;
        }

        if (_taskbarIcon.ContextMenu?.IsOpen == true)
        {
            _menuRebuildDeferredUntilClosed = true;
            return;
        }

        _menuRebuildQueued = true;
        _taskbarIcon.Dispatcher.BeginInvoke(
            () =>
            {
                _menuRebuildQueued = false;
                if (_isDisposed)
                {
                    return;
                }

                if (_taskbarIcon.ContextMenu?.IsOpen == true)
                {
                    _menuRebuildDeferredUntilClosed = true;
                    return;
                }

                RebuildMenu();
            },
            DispatcherPriority.Background);
    }

    private void RebuildMenu()
    {
        var menu = _taskbarIcon.ContextMenu!;
        menu.Items.Clear();

        menu.Items.Add(InfoRow(
            _vm.HeadlineText,
            HeadlineBrushFor(_vm.IconState.PingStatus),
            fontSize: 14,
            weight: FontWeights.SemiBold));

        if (_vm.TrendVisible)
        {
            menu.Items.Add(InfoRow(_vm.TrendText, SystemColors.ControlTextBrush, fontFamily: MonospaceFont));
        }

        if (_vm.StatsVisible)
        {
            menu.Items.Add(InfoRow(_vm.StatsText, SystemColors.GrayTextBrush, fontSize: 11, fontFamily: MonospaceFont));
        }

        if (_vm.LossVisible)
        {
            menu.Items.Add(InfoRow(_vm.LossText, LossBrushFor(_vm.IconState)));
        }

        menu.Items.Add(new Separator());

        if (_vm.ShouldShowInterfaces)
        {
            var rows = _vm.GetInterfaceRows();
            if (rows.Count > 0)
            {
                foreach (var row in rows)
                {
                    menu.Items.Add(InfoRow(row, SystemColors.GrayTextBrush, fontSize: 11));
                }

                menu.Items.Add(new Separator());
            }
        }

        menu.Items.Add(BuildDnsSubmenu());
        menu.Items.Add(new Separator());

        var prefs = new MenuItem { Header = AppStrings.TrayPreferences };
        prefs.Click += (_, _) => _vm.ShowPreferences();
        menu.Items.Add(prefs);

        var quit = new MenuItem { Header = AppStrings.QuitPingTray };
        quit.Click += (_, _) => _vm.Quit();
        menu.Items.Add(quit);
    }

    private MenuItem BuildDnsSubmenu()
    {
        var dns = new MenuItem { Header = AppStrings.DnsMenu };
        dns.Items.Add(InfoRow(_vm.GetDnsSummary(), SystemColors.GrayTextBrush, fontSize: 11));
        dns.Items.Add(new Separator());

        foreach (var option in _vm.GetDnsOptions())
        {
            var item = new MenuItem { Header = option.Label };
            var address = option.Address;
            item.Click += (_, _) => _vm.ApplyDns(address);
            dns.Items.Add(item);
        }

        return dns;
    }

    private static readonly FontFamily MonospaceFont = new("Consolas");

    private DrawingIcon RenderIcon()
    {
        var state = _vm.IconState;
        return _iconRenderer.Render(
            state.LatencyMs,
            state.LossLevel,
            state.PingStatus,
            state.HasEnoughLossSamples);
    }

    private void UpdateIcon()
    {
        var next = RenderIcon();
        var previous = _currentIcon;
        _currentIcon = next;
        _taskbarIcon.Icon = next;
        previous?.Dispose();
    }

    private static Brush HeadlineBrushFor(PingStatus status) => status switch
    {
        PingStatus.Good => SystemColors.ControlTextBrush,
        PingStatus.Warning => Brushes.DarkOrange,
        PingStatus.Bad => Brushes.Red,
        PingStatus.CaptivePortal => Brushes.Goldenrod,
        _ => SystemColors.ControlTextBrush
    };

    private static Brush LossBrushFor(TrayIconState state)
    {
        if (!state.HasEnoughLossSamples)
        {
            return SystemColors.GrayTextBrush;
        }

        return state.LossLevel switch
        {
            LossLevel.Good => SystemColors.ControlTextBrush,
            LossLevel.Warning => Brushes.DarkOrange,
            _ => Brushes.Red
        };
    }

    /// <summary>A non-interactive, colored informational menu row.</summary>
    private static MenuItem InfoRow(
        string text,
        Brush brush,
        double fontSize = 12,
        FontWeight? weight = null,
        FontFamily? fontFamily = null)
    {
        var block = new TextBlock
        {
            Text = text,
            Foreground = brush,
            FontSize = fontSize,
            FontWeight = weight ?? FontWeights.Normal
        };
        if (fontFamily is not null)
        {
            block.FontFamily = fontFamily;
        }

        return new MenuItem
        {
            Header = block,
            IsHitTestVisible = false,
            Focusable = false,
            StaysOpenOnClick = true
        };
    }

    public void Dispose()
    {
        _isDisposed = true;
        _vm.PropertyChanged -= OnViewModelPropertyChanged;
        _vm.MenuSnapshotChanged -= OnMenuSnapshotChanged;
        _vm.ErrorRaised -= OnErrorRaised;
        _taskbarIcon.ContextMenu.Opened -= OnContextMenuOpened;
        _taskbarIcon.ContextMenu.Closed -= OnContextMenuClosed;
        _taskbarIcon.Dispose();
        _currentIcon?.Dispose();
        _currentIcon = null;
    }
}

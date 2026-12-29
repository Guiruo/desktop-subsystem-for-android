using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace Pixel.Settings.Controls;

/// <summary>A settings card, as WinUI's SettingsCard lays one out: an icon, a header (the
/// setting's name and what it does) and the control on the right. The template is in
/// App.xaml; this class only carries the header and the icon.</summary>
public class CardControl : ContentControl
{
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(CardControl), new PropertyMetadata(null));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(object), typeof(CardControl), new PropertyMetadata(null));

    public CardControl()
    {
        DefaultStyleKey = typeof(CardControl);
        IsTabStop = false;
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>A Segoe Fluent Icons glyph, as a one-character string.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }
}

/// <summary>A settings card that is a button: the same layout, with a chevron, lighting up
/// under the pointer and when pressed. The template is in App.xaml.</summary>
public class CardAction : Button
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(object), typeof(CardAction), new PropertyMetadata(null));

    public static readonly DependencyProperty IsChevronVisibleProperty = DependencyProperty.Register(
        nameof(IsChevronVisible), typeof(bool), typeof(CardAction), new PropertyMetadata(true));

    public CardAction()
    {
        DefaultStyleKey = typeof(CardAction);
    }

    /// <summary>A Segoe Fluent Icons glyph, as a one-character string.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool IsChevronVisible
    {
        get => (bool)GetValue(IsChevronVisibleProperty);
        set => SetValue(IsChevronVisibleProperty, value);
    }
}

/// <summary>A settings card that opens to show more: WinUI's Expander, with an icon before
/// its header and a padding for what it opens to. It takes the Expander template and the
/// app's Expander style; the icon is put into the header here.</summary>
public class CardExpander : Expander
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(object), typeof(CardExpander),
        new PropertyMetadata(null, (d, _) => ((CardExpander)d).PlaceIcon()));

    public static readonly DependencyProperty ContentPaddingProperty = DependencyProperty.Register(
        nameof(ContentPadding), typeof(Thickness), typeof(CardExpander),
        new PropertyMetadata(new Thickness(0), (d, e) => ((CardExpander)d).Padding = (Thickness)e.NewValue));

    private object? _header;
    private bool _placing;

    public CardExpander()
    {
        DefaultStyleKey = typeof(Expander);
    }

    /// <summary>A Segoe Fluent Icons glyph, as a one-character string.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Thickness ContentPadding
    {
        get => (Thickness)GetValue(ContentPaddingProperty);
        set => SetValue(ContentPaddingProperty, value);
    }

    protected override void OnHeaderChanged(object oldHeader, object newHeader)
    {
        base.OnHeaderChanged(oldHeader, newHeader);
        if (!_placing)
        {
            _header = newHeader;
            PlaceIcon();
        }
    }

    /// <summary>The header with the icon before it, as a settings card's header sits: a 20 px
    /// icon, then the header. Without an icon the header is left as it was given.</summary>
    private void PlaceIcon()
    {
        if (Icon is not string glyph || glyph.Length == 0 || _header is not UIElement header)
        {
            return;
        }
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var icon = new FontIcon
        {
            Glyph = glyph,
            FontSize = 20,
            Margin = new Thickness(2, 0, 20, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(header, 1);
        grid.Children.Add(icon);
        grid.Children.Add(header);
        _placing = true;
        Header = grid;
        _placing = false;
    }
}

/// <summary>WinUI's ToggleSwitch as the settings pages use it. The pages bind
/// <see cref="IsChecked"/> one way to the setting and answer <see cref="Click"/>; only a
/// change the user makes (pointer, keyboard, or UI Automation's Toggle) raises Click, so
/// the binding showing what the service keeps never sends the setting back. "On" and "Off"
/// beside the switch are in the app's language.</summary>
public class ToggleSwitch : Microsoft.UI.Xaml.Controls.ToggleSwitch
{
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked), typeof(bool), typeof(ToggleSwitch),
        new PropertyMetadata(false, (d, e) =>
        {
            var toggle = (ToggleSwitch)d;
            if (toggle.IsOn != (bool)e.NewValue)
            {
                toggle.IsOn = (bool)e.NewValue;
            }
        }));

    private bool _user;

    public ToggleSwitch()
    {
        DefaultStyleKey = typeof(Microsoft.UI.Xaml.Controls.ToggleSwitch);
        OnContent = App.Text.Get("Toggle.On");
        OffContent = App.Text.Get("Toggle.Off");
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Center;
        PointerPressed += (_, _) => _user = true;
        PointerReleased += (_, _) => DispatcherQueue.TryEnqueue(() => _user = false);
        PointerCanceled += (_, _) => _user = false;
        KeyDown += (_, e) =>
        {
            if (e.Key is VirtualKey.Space or VirtualKey.Enter)
            {
                _user = true;
            }
        };
        Toggled += (_, _) =>
        {
            if (IsChecked != IsOn)
            {
                SetValue(IsCheckedProperty, IsOn);
            }
            if (FrameworkElementAutomationPeer.FromElement(this) is ToggleSwitchPeer peer)
            {
                peer.RaiseToggleStateChanged(!IsOn, IsOn);
            }
            if (_user)
            {
                _user = false;
                Click?.Invoke(this, new RoutedEventArgs());
            }
        };
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>The user changed the switch.</summary>
    public event RoutedEventHandler? Click;

    internal void MarkUser() => _user = true;

    protected override AutomationPeer OnCreateAutomationPeer() => new ToggleSwitchPeer(this);
}

/// <summary>The switch to UI Automation: a button with a toggle state, whose Toggle presses
/// it as the user would.</summary>
internal sealed class ToggleSwitchPeer : FrameworkElementAutomationPeer, IToggleProvider
{
    public ToggleSwitchPeer(ToggleSwitch owner) : base(owner)
    {
    }

    private ToggleSwitch Switch => (ToggleSwitch)Owner;

    protected override string GetClassNameCore() => nameof(ToggleSwitch);

    protected override AutomationControlType GetAutomationControlTypeCore() =>
        AutomationControlType.Button;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Toggle ? this : base.GetPattern(patternInterface);

    public ToggleState ToggleState => Switch.IsOn ? ToggleState.On : ToggleState.Off;

    public void Toggle()
    {
        if (!Switch.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }
        Switch.MarkUser();
        Switch.IsOn = !Switch.IsOn;
    }

    internal void RaiseToggleStateChanged(bool was, bool now) =>
        RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty,
            was ? ToggleState.On : ToggleState.Off, now ? ToggleState.On : ToggleState.Off);
}

/// <summary>A panel that lays its children in rows, wrapping to the next row when one is
/// full, as WPF's WrapPanel did for the widget cards and the shared-folder check boxes.</summary>
public sealed class WrapPanel : Panel
{
    protected override Size MeasureOverride(Size available)
    {
        var x = 0.0;
        var y = 0.0;
        var rowHeight = 0.0;
        var widest = 0.0;
        foreach (var child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, available.Height));
            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > available.Width)
            {
                widest = Math.Max(widest, x);
                x = 0;
                y += rowHeight;
                rowHeight = 0;
            }
            x += size.Width;
            rowHeight = Math.Max(rowHeight, size.Height);
        }
        widest = Math.Max(widest, x);
        return new Size(double.IsInfinity(available.Width) ? widest : available.Width, y + rowHeight);
    }

    protected override Size ArrangeOverride(Size final)
    {
        var x = 0.0;
        var y = 0.0;
        var rowHeight = 0.0;
        foreach (var child in Children)
        {
            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > final.Width)
            {
                x = 0;
                y += rowHeight;
                rowHeight = 0;
            }
            child.Arrange(new Rect(x, y, size.Width, size.Height));
            x += size.Width;
            rowHeight = Math.Max(rowHeight, size.Height);
        }
        return final;
    }
}

/// <summary>Enables a control inside a list row while its page's view model is idle.
/// WinUI bindings cannot reach an ancestor's data context, so the row says whose idle it
/// follows: <c>l:Idle.Enabled="Games"</c>.</summary>
public static class Idle
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(string), typeof(Idle), new PropertyMetadata(null, OnEnabledChanged));

    public static string? GetEnabled(DependencyObject element) =>
        (string?)element.GetValue(EnabledProperty);

    public static void SetEnabled(DependencyObject element, string? value) =>
        element.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Control control || e.NewValue is not string which)
        {
            return;
        }
        INotifyPropertyChanged vm = which == "Widgets" ? App.Widgets : App.Games;
        bool IsIdle() => which == "Widgets" ? App.Widgets.IsIdle : App.Games.IsIdle;
        void Update(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName is null or "IsIdle" or "")
            {
                control.IsEnabled = IsIdle();
            }
        }
        control.IsEnabled = IsIdle();
        vm.PropertyChanged += Update;
        control.Unloaded += (_, _) => vm.PropertyChanged -= Update;
    }
}

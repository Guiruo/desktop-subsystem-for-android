using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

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
        // WinUI's Expander has no OnHeaderChanged to override; its Header is a dependency
        // property, so the header the page gives is watched through its change callback.
        RegisterPropertyChangedCallback(HeaderProperty, OnHeaderChanged);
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

    private void OnHeaderChanged(DependencyObject sender, DependencyProperty property)
    {
        if (!_placing)
        {
            _header = Header;
            PlaceIcon();
        }
    }

    /// <summary>The header with the icon before it, as a settings card's header sits: a 20 px
    /// icon, then the header. Without an icon the header is left as it was given.</summary>
    private void PlaceIcon()
    {
        if (Icon is not string glyph || glyph.Length == 0 || _header is not FrameworkElement header)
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
        // The header may already sit in the grid an earlier placing made (the icon set
        // after the header, or changed): an element has one parent, so it leaves that
        // grid before it joins this one.
        if (header.Parent is Panel placed)
        {
            placed.Children.Remove(header);
        }
        Grid.SetColumn(header, 1);
        grid.Children.Add(icon);
        grid.Children.Add(header);
        _placing = true;
        Header = grid;
        _placing = false;
    }
}

/// <summary>WinUI's ToggleSwitch as the settings pages use it. WinUI's switch is sealed,
/// so this wraps one by composition and keeps the pages' surface: they bind
/// <see cref="IsChecked"/> one way to the setting and answer <see cref="Click"/>; only a
/// change the user makes (pointer, keyboard, or UI Automation's Toggle on the switch
/// inside) raises Click, so the binding showing what the service keeps never sends the
/// setting back. "On" and "Off" beside the switch are in the app's language, and the
/// name, help text and tool tip the page sets on this control are passed to the switch
/// inside, which is the element UI Automation and the pointer meet.</summary>
public class ToggleSwitch : ContentControl
{
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked), typeof(bool), typeof(ToggleSwitch),
        new PropertyMetadata(false, (d, e) =>
        {
            var toggle = (ToggleSwitch)d;
            if (toggle._switch.IsOn != (bool)e.NewValue)
            {
                toggle._switch.IsOn = (bool)e.NewValue;
            }
        }));

    private readonly Microsoft.UI.Xaml.Controls.ToggleSwitch _switch;

    public ToggleSwitch()
    {
        // The wrapper takes ContentControl's template, which only presents the switch.
        DefaultStyleKey = typeof(ContentControl);
        _switch = new Microsoft.UI.Xaml.Controls.ToggleSwitch
        {
            OnContent = App.Text.Get("Toggle.On"),
            OffContent = App.Text.Get("Toggle.Off"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Content = _switch;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Center;
        // Tab reaches the switch inside, not this wrapper around it.
        IsTabStop = false;
        _switch.Toggled += (_, _) =>
        {
            // A change the binding made has already brought IsChecked to the switch's new
            // state before the switch was set, so IsChecked still holding the old state
            // is what marks a change as the user's own, however they made it.
            var user = IsChecked != _switch.IsOn;
            if (user)
            {
                SetValue(IsCheckedProperty, _switch.IsOn);
                Click?.Invoke(this, new RoutedEventArgs());
            }
        };
        RegisterPropertyChangedCallback(AutomationProperties.NameProperty,
            (_, _) => AutomationProperties.SetName(_switch, AutomationProperties.GetName(this)));
        RegisterPropertyChangedCallback(AutomationProperties.HelpTextProperty,
            (_, _) => AutomationProperties.SetHelpText(_switch, AutomationProperties.GetHelpText(this)));
        RegisterPropertyChangedCallback(AutomationProperties.AutomationIdProperty,
            (_, _) => AutomationProperties.SetAutomationId(_switch, AutomationProperties.GetAutomationId(this)));
        RegisterPropertyChangedCallback(ToolTipService.ToolTipProperty,
            (_, _) => ToolTipService.SetToolTip(_switch, ToolTipService.GetToolTip(this)));
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>The user changed the switch.</summary>
    public event RoutedEventHandler? Click;

    protected override AutomationPeer OnCreateAutomationPeer() => new ToggleSwitchPeer(this);
}

/// <summary>The wrapper to UI Automation: not an element of its own in the control or
/// content view, so a screen reader meets the switch inside directly, with its native
/// toggle pattern and state, and no unnamed box around it.</summary>
internal sealed class ToggleSwitchPeer : FrameworkElementAutomationPeer
{
    public ToggleSwitchPeer(ToggleSwitch owner) : base(owner)
    {
    }

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;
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

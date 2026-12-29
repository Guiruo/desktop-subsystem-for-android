using System.Globalization;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace Pixel.Settings;

/// <summary>True shows, false collapses: WPF's BooleanToVisibilityConverter, which WinUI
/// does not have.</summary>
public sealed class VisibleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        value is Visibility.Visible;
}

/// <summary>Something there shows, nothing collapses: a card's icon or content presenter
/// when the card has none.</summary>
public sealed class NotNullVisibleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>The name of a control in a list row: "Open, Notes" in the row of Notes. A list
/// repeats its buttons in every row, and a screen reader that reads "Open" alone does not
/// say whose it is. In XAML the row's label is bound through this converter with the key of
/// what the control does as the parameter; a parameter of the form <c>Key|ItemKey</c> names
/// a fixed item instead (a button several cards repeat, such as "Change as administrator",
/// names its card).</summary>
public sealed class ItemNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var text = parameter as string ?? "";
        var split = text.IndexOf('|');
        if (split >= 0)
        {
            return AccessibleText.ItemName(App.Text, text[..split], App.Text.Get(text[(split + 1)..]));
        }
        return AccessibleText.ItemName(App.Text, text, value?.ToString() ?? "");
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>A text, or a named text from the tables when there is none: a tool tip that is
/// the row's own explanation where it has one and the setting's where it does not.</summary>
public sealed class FallbackTextConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, string language) =>
        value as string ?? (parameter is string key ? App.Text.Get(key) : null);

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>The accent brush while a card is the highlighted one, clear otherwise: the ring
/// around the app a task window's App info opened the Apps page at.</summary>
public sealed class HighlightBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is true
            ? Application.Current.Resources["AccentTextFillColorPrimaryBrush"]
            : new SolidColorBrush(Microsoft.UI.Colors.Transparent);

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>What a screen reader reads for a row of the log: the time, the priority as a word,
/// the tag and the message, in the user's language.</summary>
public sealed class LogLineNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is LogLine line ? line.Spoken(App.Text) : value?.ToString() ?? "";

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>A thin strip that shows a step without a measure, with an indicator that slides
/// across it. A plain panel has no place in UI Automation's control view, so a screen reader
/// did not know the window was busy; this one reads as a progress bar with the name set on
/// it.</summary>
public class ProgressStrip : Grid
{
    protected override AutomationPeer OnCreateAutomationPeer() => new ProgressStripAutomationPeer(this);
}

/// <summary>A progress bar that has no measure: it reports no value, as an indeterminate
/// progress bar does.</summary>
public sealed class ProgressStripAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    public ProgressStripAutomationPeer(ProgressStrip owner) : base(owner)
    {
    }

    protected override string GetClassNameCore() => nameof(ProgressStrip);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;

    protected override object GetPatternCore(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);

    // A list of children would expose the strip's two drawn borders as unnamed parts.
    protected override IList<AutomationPeer>? GetChildrenCore() => null;

    double IRangeValueProvider.Value => 0;

    bool IRangeValueProvider.IsReadOnly => true;

    double IRangeValueProvider.Maximum => 100;

    double IRangeValueProvider.Minimum => 0;

    double IRangeValueProvider.LargeChange => 0;

    double IRangeValueProvider.SmallChange => 0;

    void IRangeValueProvider.SetValue(double value) => throw new InvalidOperationException("a progress strip is read only");
}

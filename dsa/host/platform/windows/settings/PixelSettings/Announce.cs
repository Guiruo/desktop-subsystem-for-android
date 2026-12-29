using Pixel.Settings.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace Pixel.Settings;

/// <summary>Tells a screen reader what changed on the page, through a UI Automation
/// notification, as WinUI's InfoBar does. A notice bar opens or changes its words without
/// moving the keyboard focus, so a user who does not see the screen heard nothing when an
/// error or a result appeared. Every notice bar takes <c>Announce.Changes</c> from its style
/// in App.xaml: it reads out its title and message when it opens, and again when they change
/// while it is open. Bars already open when their page shows are read with the page, not
/// announced.</summary>
public static class Announce
{
    public static readonly DependencyProperty ChangesProperty = DependencyProperty.RegisterAttached(
        "Changes", typeof(bool), typeof(Announce), new PropertyMetadata(false, OnChangesChanged));

    public static bool GetChanges(DependencyObject element) => (bool)element.GetValue(ChangesProperty);

    public static void SetChanges(DependencyObject element, bool value) => element.SetValue(ChangesProperty, value);

    /// <summary>What the bar last told, so a binding that sets the same words again is quiet.</summary>
    private static readonly DependencyProperty SaidProperty = DependencyProperty.RegisterAttached(
        "Said", typeof(string), typeof(Announce), new PropertyMetadata(null));

    /// <summary>Whether a check of the bar is already queued: its title, message and state
    /// change one binding at a time, and they are read once, together.</summary>
    private static readonly DependencyProperty QueuedProperty = DependencyProperty.RegisterAttached(
        "Queued", typeof(bool), typeof(Announce), new PropertyMetadata(false));

    private static readonly DependencyProperty TokensProperty = DependencyProperty.RegisterAttached(
        "Tokens", typeof(List<long>), typeof(Announce), new PropertyMetadata(null));

    private static void OnChangesChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not InfoBar bar)
        {
            return;
        }
        bar.Loaded -= OnLoaded;
        bar.Unloaded -= OnUnloaded;
        Watch(bar, false);
        if ((bool)e.NewValue)
        {
            bar.Loaded += OnLoaded;
            bar.Unloaded += OnUnloaded;
            if (bar.IsLoaded)
            {
                Start(bar);
            }
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is InfoBar bar)
        {
            Start(bar);
        }
    }

    // The watch is dropped while the bar is off screen, so a page that is navigated away
    // from is not held by its bars' callbacks.
    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is InfoBar bar)
        {
            Watch(bar, false);
        }
    }

    private static void Start(InfoBar bar)
    {
        bar.SetValue(SaidProperty, bar.IsOpen ? Words(bar) : null);
        Watch(bar, false);
        Watch(bar, true);
    }

    private static void Watch(InfoBar bar, bool on)
    {
        if (bar.GetValue(TokensProperty) is List<long> tokens)
        {
            var properties = new[] { InfoBar.IsOpenProperty, InfoBar.TitleProperty, InfoBar.MessageProperty };
            for (var i = 0; i < tokens.Count && i < properties.Length; i++)
            {
                bar.UnregisterPropertyChangedCallback(properties[i], tokens[i]);
            }
            bar.SetValue(TokensProperty, null);
        }
        if (on)
        {
            bar.SetValue(TokensProperty, new List<long>
            {
                bar.RegisterPropertyChangedCallback(InfoBar.IsOpenProperty, OnBarChanged),
                bar.RegisterPropertyChangedCallback(InfoBar.TitleProperty, OnBarChanged),
                bar.RegisterPropertyChangedCallback(InfoBar.MessageProperty, OnBarChanged),
            });
        }
    }

    private static void OnBarChanged(DependencyObject sender, DependencyProperty property)
    {
        if (sender is not InfoBar bar || (bool)bar.GetValue(QueuedProperty))
        {
            return;
        }
        bar.SetValue(QueuedProperty, true);
        bar.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            bar.SetValue(QueuedProperty, false);
            Tell(bar);
        });
    }

    private static void Tell(InfoBar bar)
    {
        if (!bar.IsLoaded || !bar.IsOpen)
        {
            // A bar that closes is quiet, and says its words again when it opens again.
            bar.SetValue(SaidProperty, null);
            return;
        }
        var words = Words(bar);
        if (words.Length == 0 || words == (string?)bar.GetValue(SaidProperty))
        {
            return;
        }
        bar.SetValue(SaidProperty, words);
        Say(bar, words, bar.Severity == InfoBarSeverity.Error);
    }

    private static string Words(InfoBar bar) => AccessibleText.Notice(App.Text, bar.Title, bar.Message);

    /// <summary>Has a screen reader say <paramref name="words"/>, as from
    /// <paramref name="source"/>. An important message (an error) is read at once, in place of
    /// what the reader was saying; any other waits its turn.</summary>
    public static void Say(UIElement source, string words, bool important = false)
    {
        if (string.IsNullOrWhiteSpace(words))
        {
            return;
        }
        var peer = FrameworkElementAutomationPeer.FromElement(source)
            ?? FrameworkElementAutomationPeer.CreatePeerForElement(source);
        peer?.RaiseNotificationEvent(
            AutomationNotificationKind.Other,
            important ? AutomationNotificationProcessing.ImportantMostRecent : AutomationNotificationProcessing.MostRecent,
            words,
            "PixelSettingsNotice");
    }
}

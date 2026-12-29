using Pixel.Settings.Core;
using Microsoft.UI.Dispatching;
using Windows.Foundation;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Pixel.Settings;

/// <summary>Runs a page's polling timers only while the page is loaded and its window is shown
/// and not minimised (<see cref="PagePolling"/>). Each tick starts a <c>pixel</c> process, so a
/// minimised settings window kept polling every few seconds for nobody.</summary>
internal static class PollingTimers
{
    // One count for the whole app: two pages that poll fill it together.
    private static readonly PollCompaction Compaction = new();

    /// <summary>A tick handler that runs <paramref name="poll"/>, and skips a tick that comes
    /// while the last poll still runs, so a slow poll never piles up behind the timer. Every
    /// <see cref="PollCompaction.Every"/> polls it has the heap compacted.</summary>
    public static EventHandler<object> Once(Func<Task> poll)
    {
        var flight = new SingleFlight();
        return async (_, _) =>
        {
            if (!flight.Running)
            {
                await flight.RunAsync(poll);
                if (Compaction.Polled())
                {
                    WorkingSetTrim.Polled(DispatcherQueue.GetForCurrentThread());
                }
            }
        };
    }

    public static void Attach(Page page, params DispatcherTimer[] timers)
    {
        Window? window = null;
        var loaded = false;

        void Update()
        {
            var minimized = window?.AppWindow.Presenter is OverlappedPresenter
            {
                State: OverlappedPresenterState.Minimized,
            };
            var run = PagePolling.ShouldPoll(loaded, window?.Visible ?? false, minimized);
            foreach (var timer in timers)
            {
                if (run && !timer.IsEnabled)
                {
                    timer.Start();
                }
                else if (!run)
                {
                    timer.Stop();
                }
            }
        }

        TypedEventHandler<AppWindow, AppWindowChangedEventArgs> changed = (_, _) => Update();
        TypedEventHandler<object, WindowVisibilityChangedEventArgs> visibility = (_, _) => Update();
        page.Loaded += (_, _) =>
        {
            loaded = true;
            window = App.MainWindow;
            if (window is not null)
            {
                window.AppWindow.Changed += changed;
                window.VisibilityChanged += visibility;
            }
            Update();
        };
        page.Unloaded += (_, _) =>
        {
            loaded = false;
            if (window is not null)
            {
                window.AppWindow.Changed -= changed;
                window.VisibilityChanged -= visibility;
            }
            Update();
            window = null;
        };
    }
}

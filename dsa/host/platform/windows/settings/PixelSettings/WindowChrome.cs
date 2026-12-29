using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;

namespace Pixel.Settings;

/// <summary>
/// The frame both windows share: light Mica behind the content, the content extended into
/// the title bar with the app's own icon and title there (the caption buttons stay the
/// system's, transparent over the Mica), the original author's icon on the taskbar, and the
/// window placed in the work area of the monitor the pointer is on. The title bar dims while
/// another window has the focus, as the title bars Windows draws do
/// (<see cref="TitleBarActivation"/>).
/// </summary>
internal static class WindowChrome
{
    /// <summary>The window that last had the focus, whose XamlRoot dialogs open in.</summary>
    internal static Window? ActiveWindow { get; private set; }

    /// <summary>
    /// Sets <paramref name="window"/> up. <paramref name="titleBar"/> is the element drawn in
    /// the title bar (icon and title, about 40 px tall, vertically centred); it becomes the
    /// drag region. <paramref name="iconPath"/> is the .ico beside the exe, the original
    /// author's, shown on the taskbar and in Alt+Tab. The size is the preferred size in
    /// DIPs; on a screen too small for it the window opens smaller, inside the work area.
    /// </summary>
    public static void Setup(
        Window window,
        FrameworkElement titleBar,
        string iconPath,
        string title,
        double width,
        double height,
        double minWidth,
        double minHeight,
        bool resizable = true,
        bool maximizable = true,
        Action<bool>? onActivated = null)
    {
        window.Title = title;
        ActiveWindow ??= window;
        window.Activated += (_, e) =>
        {
            var active = e.WindowActivationState != WindowActivationState.Deactivated;
            if (active)
            {
                ActiveWindow = window;
            }
            TitleBarActivation.Apply(window, active);
            onActivated?.Invoke(active);
        };
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(ActiveWindow, window))
            {
                ActiveWindow = null;
            }
        };

        // Light Mica; where Mica is not available (Windows 10) the light theme's solid
        // background stands, as the app's resources draw it.
        if (MicaController.IsSupported())
        {
            window.SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base };
        }
        if (window.Content is FrameworkElement root)
        {
            root.RequestedTheme = ElementTheme.Light;
        }

        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(titleBar);

        var appWindow = window.AppWindow;
        if (File.Exists(iconPath))
        {
            appWindow.SetIcon(iconPath);
        }
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = resizable;
            presenter.IsMaximizable = maximizable;
            presenter.IsMinimizable = true;
        }
        TitleBarActivation.Apply(window, active: true);
        StartupPlacement.Place(window, width, height, minWidth, minHeight);
    }

    /// <summary>The window's handle, for the file pickers and dialogs that ask for one.</summary>
    public static IntPtr Handle(Window window) => WindowNative.GetWindowHandle(window);

    /// <summary>The XamlRoot a dialog opens in: the active window's, or null before any
    /// window shows.</summary>
    public static XamlRoot? DialogRoot => ActiveWindow?.Content?.XamlRoot;
}

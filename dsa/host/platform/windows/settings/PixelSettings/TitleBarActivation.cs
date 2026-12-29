using System.IO;
using System.Runtime.InteropServices;
using Pixel.Settings.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Pixel.Settings;

/// <summary>
/// Gives a window's own title bar the colours Windows gives the title bars it draws, so the
/// bar shows whether the window has the focus. The settings window and the APK Installer
/// draw their title bars themselves (their content extends into it, the caption buttons
/// transparent over the Mica); <see cref="TitleBarLook"/> holds the choice: the backdrop and
/// a dimmed title, the accent colour when "Show accent colour on title bars" is on, or the
/// high contrast theme's caption colours. The colours are read again each time the window
/// is activated, so a change in Windows Settings is picked up without a restart.
/// </summary>
internal static class TitleBarActivation
{
    /// <summary>Colours the caption buttons and the bar's background for the window's state.
    /// The title text and icon themselves are dimmed by the window, which owns them.</summary>
    public static void Apply(Window window, bool active)
    {
        var look = TitleBarLook.For(ReadSystem());
        var titleBar = window.AppWindow.TitleBar;
        titleBar.BackgroundColor = Colour(active ? look.ActiveFill : look.InactiveFill);
        titleBar.InactiveBackgroundColor = Colour(look.InactiveFill);
        titleBar.ForegroundColor = Colour(active ? look.ActiveText : look.InactiveText);
        titleBar.InactiveForegroundColor = Colour(look.InactiveText);
        // The caption buttons stay transparent over the Mica, in the title's colour.
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = Colour(active ? look.ActiveText : look.InactiveText);
        titleBar.ButtonInactiveForegroundColor = Colour(look.InactiveText);
        titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x1A, 0x00, 0x00, 0x00);
        titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x33, 0x00, 0x00, 0x00);
    }

    /// <summary>A colour, or clear for the backdrop and the theme's own text colour.</summary>
    private static Color Colour(uint? argb) => argb is { } colour
        ? Color.FromArgb((byte)(colour >> 24), (byte)(colour >> 16), (byte)(colour >> 8), (byte)colour)
        : Colors.Transparent;

    private static TitleBarSystem ReadSystem()
    {
        var highContrast = false;
        try
        {
            highContrast = new AccessibilitySettings().HighContrast;
        }
        catch (Exception e) when (e is InvalidOperationException or COMException)
        {
            // Without the answer the bar follows the ordinary look.
        }
        bool prevalence = false;
        uint? accent = null, inactive = null;
        try
        {
            using var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            prevalence = dwm?.GetValue("ColorPrevalence") is int on && on != 0;
            // AccentColor is the colour Windows 11 draws an active title bar in; Windows 10
            // without it uses the colorization colour, which is already 0xAARRGGBB.
            accent = dwm?.GetValue("AccentColor") is int abgr
                ? TitleBarLook.FromAbgr(unchecked((uint)abgr))
                : dwm?.GetValue("ColorizationColor") is int argb ? unchecked((uint)argb) : null;
            inactive = dwm?.GetValue("AccentColorInactive") is int inactiveAbgr
                ? TitleBarLook.FromAbgr(unchecked((uint)inactiveAbgr))
                : null;
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // Unreadable settings leave the title bar on the backdrop.
        }
        return new TitleBarSystem(highContrast, prevalence, accent, inactive,
            SystemColour(2), SystemColour(9), SystemColour(3), SystemColour(19));
    }

    /// <summary>A system colour as 0xAARRGGBB: active caption, caption text, inactive caption
    /// and inactive caption text, for the high contrast theme.</summary>
    private static uint SystemColour(int index)
    {
        var colour = GetSysColor(index);
        return 0xFF000000u | (uint)(colour & 0xFF) << 16 | (uint)(colour & 0xFF00) | (uint)((colour >> 16) & 0xFF);
    }

    [DllImport("user32.dll")]
    private static extern int GetSysColor(int index);
}

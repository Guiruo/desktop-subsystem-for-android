using System.Globalization;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Pixel.ApkInstaller;

public partial class App : Application
{
    internal static ITextSource Text { get; } = new ResourceText();

    /// <summary>The argument that names the APK to show: the .apk association runs the app with
    /// it, and so do the settings app and the app window host when they hand an APK on.</summary>
    internal const string InstallApkArgument = "--install-apk";

    /// <summary>The app's own identity in the taskbar, apart from the settings app's, so its
    /// windows group under its own name and icon.</summary>
    internal const string AppUserModelId = "Guiruo.PixelForWindows.ApkInstaller";

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, PreserveSig = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
        var arguments = Environment.GetCommandLineArgs().Skip(1).ToArray();
        // `--lang ko-KR` shows the app in another language than the user's display language,
        // for pictures of each language taken on one machine. Without it the display
        // language decides, so a Simplified Chinese system opens in Simplified Chinese.
        var lang = Array.IndexOf(arguments, "--lang");
        if (lang >= 0 && lang + 1 < arguments.Length)
        {
            try
            {
                var culture = CultureInfo.GetCultureInfo(arguments[lang + 1]);
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                CultureInfo.CurrentUICulture = culture;
            }
            catch (CultureNotFoundException)
            {
            }
        }
        // Japanese and Chinese are drawn in their own UI fonts, not in Malgun Gothic's Korean
        // forms of the same characters.
        var language = UiLanguage.Resolve(CultureInfo.CurrentUICulture);
        if (UiFonts.For(language) is { } fonts)
        {
            Resources["TextFont"] = new FontFamily(fonts.Text);
            Resources["DisplayFont"] = new FontFamily(fonts.Display);
            Resources["StrongTextFont"] = new FontFamily(fonts.StrongText);
            Resources["StrongDisplayFont"] = new FontFamily(fonts.StrongDisplay);
        }
        // Malgun Gothic, Microsoft YaHei UI and Microsoft JhengHei UI have no Semibold: a
        // strong font would draw Korean and Chinese titles in Bold.
        if (UiFonts.HasNoSemibold(language))
        {
            Resources["StrongTextFont"] = Resources["TextFont"];
            Resources["StrongDisplayFont"] = Resources["DisplayFont"];
        }
        var path = ApkPath(arguments);
        if (path is null)
        {
            // Started without a file (by hand, or from Open with on nothing): ask for one.
            // The picker needs a window to belong to, so a small host window stands behind it.
            _ = PickAndOpenAsync();
            return;
        }
        InstallerWindow.Open(path);
    }

    private async Task PickAndOpenAsync()
    {
        var title = Brand.WindowTitle(Text);
        var host = new Window
        {
            Title = title,
            Content = new Grid
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = Text.Get("ApkWindow_Reading"),
                        Margin = new Thickness(24),
                        FontFamily = (FontFamily)Resources["TextFont"],
                        FontSize = 14,
                    },
                },
            },
        };
        host.Activate();
        var picker = new Windows.Storage.Pickers.FileOpenPicker
        {
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Downloads,
        };
        foreach (var extension in new[] { ".apk", ".xapk", ".apks", ".apkm" })
        {
            picker.FileTypeFilter.Add(extension);
        }
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(
            picker, WinRT.Interop.WindowNative.GetWindowHandle(host));
        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            Exit();
            return;
        }
        InstallerWindow.Open(file.Path);
        host.Close();
    }

    /// <summary>The APK the command line names: after --install-apk, or on its own, as Open
    /// with passes it.</summary>
    internal static string? ApkPath(string[] args)
    {
        var at = Array.IndexOf(args, InstallApkArgument);
        if (at >= 0)
        {
            return at + 1 < args.Length ? args[at + 1] : null;
        }
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--lang")
            {
                i++;
                continue;
            }
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                return Path.GetFullPath(args[i]);
            }
        }
        return null;
    }
}

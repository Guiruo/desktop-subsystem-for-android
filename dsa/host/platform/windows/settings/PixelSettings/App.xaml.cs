using System.IO;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Pixel.Settings;

public partial class App : Application
{
    internal static ITextSource Text { get; } = new ResourceText();
    private static readonly ProcessPixelCli Cli = new(ProcessPixelCli.Locate(AppContext.BaseDirectory));
    internal static PixelService Service { get; } = new(Cli);
    // Each page's view model is made when it is first used, not all of them at start: a
    // window that shows one page holds that page's state alone. The UI thread is the only
    // one that asks, so the first use makes it once.
    private static LogViewModel? _logs;
    private static GeneralViewModel? _general;
    private static SettingsViewModel? _settings;
    private static ProgramUpdateViewModel? _programUpdate;
    private static MemoryViewModel? _memory;
    private static InstallViewModel? _install;
    private static AppsViewModel? _apps;
    private static WidgetsViewModel? _widgets;
    private static DeviceIdentityViewModel? _deviceIdentity;
    private static BackgroundViewModel? _background;
    private static GamesViewModel? _games;
    private static AndroidVersionViewModel? _androidVersion;
    internal static LogViewModel Logs => _logs ??= new(Cli, Service, Text);
    internal static GeneralViewModel General => _general ??= new(Service, Text);
    internal static SettingsViewModel Settings => _settings ??= new(Service, Text);
    internal static ProgramUpdateViewModel ProgramUpdate => _programUpdate ??= new(Service, Text);
    internal static MemoryViewModel Memory => _memory ??= new(Service, Text);
    internal static InstallViewModel Install => _install ??= new(Service, Text);
    internal static AppsViewModel Apps => _apps ??= new(new AppsService(Cli), Text);
    internal static WidgetsViewModel Widgets => _widgets ??= new(Service, Text, Cli);
    internal static DeviceIdentityViewModel DeviceIdentity => _deviceIdentity ??= new(Cli, Service, Text);
    internal static BackgroundViewModel Background => _background ??= new(Service, Text);
    internal static GamesViewModel Games => _games ??= new(Service, Text);
    internal static AndroidVersionViewModel AndroidVersion => _androidVersion ??= new(Cli, Text);

    /// <summary>The settings window, while it is open: pages poll only while it shows, and
    /// dialogs open in it.</summary>
    internal static MainWindow? MainWindow { get; set; }

    /// <summary>The argument that names an APK to install. Earlier releases associated APK files
    /// with the settings app and this argument; the app now hands such an APK on to the APK
    /// Installer, its own program beside it, and shows no settings.</summary>
    internal const string InstallApkArgument = "--install-apk";

    /// <summary>The argument that names an app to uninstall: the UninstallString of each
    /// Android app in Windows' list of installed apps runs the app with it.</summary>
    internal const string UninstallAppArgument = "--uninstall-app";

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var arguments = Environment.GetCommandLineArgs();
        General.Updating = () => ProgramUpdate.InProgress;
        // Each app's "Follow the default" says where the Display page's choice takes it now.
        Apps.Follow(Settings);
        // `--lang ko-KR` shows the app in another language than the user's display language,
        // for pictures of each language taken on one machine. Without it the display
        // language decides, so a Simplified Chinese system opens in Simplified Chinese.
        var lang = Array.IndexOf(arguments, "--lang");
        if (lang >= 0 && lang + 1 < arguments.Length)
        {
            try
            {
                var culture = System.Globalization.CultureInfo.GetCultureInfo(arguments[lang + 1]);
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
                System.Globalization.CultureInfo.CurrentUICulture = culture;
            }
            catch (System.Globalization.CultureNotFoundException)
            {
            }
        }
        // Japanese and Chinese are drawn in their own UI fonts, not in Malgun Gothic's Korean
        // forms of the same characters.
        var language = UiLanguage.Resolve(System.Globalization.CultureInfo.CurrentUICulture);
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
        // The app opens on the settings, or, given an APK, hands it to the APK Installer.
        var at = Array.IndexOf(arguments, InstallApkArgument);
        if (at >= 0 && at + 1 < arguments.Length)
        {
            if (Shell.OpenApkInstaller(arguments[at + 1]) is { } why)
            {
                _ = Shell.Tell(Text.Get("ApkWindow_Caption"), why);
            }
            Exit();
            return;
        }
        // Windows' list of installed apps opens the uninstall window alone, with no console.
        var uninstall = Array.IndexOf(arguments, UninstallAppArgument);
        if (uninstall >= 0 && uninstall + 1 < arguments.Length)
        {
            UninstallAppWindow.Open(arguments[uninstall + 1]);
            return;
        }
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }

    /// <summary>The folder Pixel is installed in: the settings app's folder is inside it.</summary>
    internal static string InstallFolder =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));

    /// <summary>The machine's Pixel folder the installer recorded, or null when it recorded
    /// none.</summary>
    internal static string? DataFolder
    {
        get
        {
            try
            {
                using var key = Microsoft.Win32.RegistryKey
                    .OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64)
                    .OpenSubKey(Pixel.Settings.Core.PixelNames.RegistryKeyPath);
                return (key?.GetValue("DataFolder") as string)?.TrimEnd('\\');
            }
            catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                return null;
            }
        }
    }
}

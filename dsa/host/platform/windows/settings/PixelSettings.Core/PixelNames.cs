namespace Pixel.Settings.Core;

/// <summary>
/// Every name this fork shares with the host side, in one place so the two sides can be
/// aligned by changing this file alone: the data folder, the CLI and its environment
/// override, the registry key the installer records the data folder under, and the words
/// the service's own messages are recognised by. The host side owns the same list; when
/// it renames one of these, this is the only file here that follows.
/// </summary>
public static class PixelNames
{
    /// <summary>The product's display name.</summary>
    public const string ProductName = "归若的Pixel For Windows";

    /// <summary>The data folder under %LOCALAPPDATA% and %ProgramData%.</summary>
    public const string DataFolderName = "Pixel";

    /// <summary>The host configuration file in the data folder.</summary>
    public const string HostConfigFileName = "pixel-hostd.json";

    /// <summary>The command-line program beside the settings folder.</summary>
    public const string CliFileName = "pixel.exe";

    /// <summary>The environment variable that points at the CLI when it is elsewhere.</summary>
    public const string CliEnvironmentVariable = "PIXEL_CLI";

    /// <summary>The window manager program in the install folder.</summary>
    public const string WindowManagerFileName = "pixel-wm.exe";

    /// <summary>The registry key (HKLM) the installer records the data folder under.</summary>
    public const string RegistryKeyPath = @"SOFTWARE\Guiruo\PixelForWindows";

    /// <summary>The settings program's file name.</summary>
    public const string SettingsFileName = "PixelSettings.exe";

    /// <summary>The APK installer's file name, beside the settings program.</summary>
    public const string ApkInstallerFileName = "PixelApkInstaller.exe";

    /// <summary>The words the CLI's error carries when the service cannot be reached; the
    /// pages recognise that failure by them.</summary>
    public const string ServiceUnreachableText = "cannot reach the Pixel service";

    /// <summary>The device-identity source word for the product's own default value, as the
    /// service reports it (the other source is "computer").</summary>
    public const string IdentityDefaultSource = "pixel";
}

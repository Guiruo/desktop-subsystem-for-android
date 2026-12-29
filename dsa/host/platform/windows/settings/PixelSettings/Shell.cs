using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace Pixel.Settings;

/// <summary>What the app does on this machine itself: opening folders, asking the user, and
/// restarting the user's window manager. None of it changes a setting.</summary>
internal static class Shell
{
    /// <summary>This user's Pixel logs: the window manager's and the app windows'.</summary>
    public static string UserLogFolder => Pixel.Settings.Core.StoragePaths.UserLogs;

    /// <summary>The service's and Android's logs: the folder the service reports, or the
    /// machine's Pixel folder's when it has not answered.</summary>
    public static string ServiceLogFolder(string? reported) =>
        Pixel.Settings.Core.StoragePaths.MachineLogs(reported, App.DataFolder);

    public static string LicenseFolder => Path.Combine(App.InstallFolder, "licenses");

    public static async void OpenFolder(string path)
    {
        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path }, UseShellExecute = false });
                return;
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                await Tell(App.Text.Get("FolderMissingTitle"), $"{path}\n{e.Message}");
                return;
            }
        }
        await Tell(App.Text.Get("FolderMissingTitle"), string.Format(App.Text.Get("FolderMissingBody"), path));
    }

    // One dialog at a time: WinUI allows a single ContentDialog per XamlRoot, where the
    // WPF message boxes could stack. Asks queue behind the dialog that is open.
    private static readonly SemaphoreSlim DialogGate = new(1, 1);

    public static async Task Tell(string title, string message) =>
        await ShowAsync(title, message, App.Text.Get("OkButton"), null);

    /// <summary>Asks a question with two answers; true for <paramref name="yes"/>, false for
    /// <paramref name="no"/> or the dialog closed.</summary>
    public static async Task<bool> Ask(string title, string message, string yes, string no) =>
        await ShowAsync(title, message, yes, no);

    public static async Task<bool> Confirm(string title, string message, string action) =>
        await ShowAsync(title, message, action, App.Text.Get("CancelButton"));

    private static async Task<bool> ShowAsync(string title, string message, string primary, string? close)
    {
        if (WindowChrome.DialogRoot is not { } root)
        {
            // No window yet (an APK handed on before the settings window opens): the system's
            // own message box, which needs no XamlRoot.
            return MessageBoxW(IntPtr.Zero, message, title,
                close is null ? 0x00000040u : 0x00000024u) == 6;
        }
        await DialogGate.WaitAsync();
        try
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = primary,
                CloseButtonText = close ?? "",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = root,
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        finally
        {
            DialogGate.Release();
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

    /// <summary>Copies text to the clipboard. False when another program holds it, and then
    /// nothing is copied.</summary>
    public static bool CopyText(string text)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
            Clipboard.Flush();
            return true;
        }
        catch (Exception e) when (e is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Shows the check mark on a copy button for a moment, then the copy glyph
    /// again. The button's content is the glyph the page gave it.</summary>
    public static async Task ShowCopiedAsync(Button button)
    {
        var before = button.Content;
        button.Content = new FontIcon { Glyph = "\uE73E", FontSize = 16 };
        await Task.Delay(1500);
        button.Content = before;
    }

    /// <summary>Whether this app runs as an administrator (elevated).</summary>
    public static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        return new System.Security.Principal.WindowsPrincipal(identity)
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    /// <summary>Runs the pixel command with <paramref name="args"/> as an administrator: Windows
    /// asks the user to allow it. Returns an error to show, or null.</summary>
    public static async Task<string?> RunPixelElevated(params string[] args)
    {
        var start = new ProcessStartInfo(ProcessPixelCliPath)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }
        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return App.Text.Get("Problem_CliMissing");
            }
            await process.WaitForExitAsync();
            return process.ExitCode == 0
                ? null
                : string.Format(App.Text.Get("ElevatedFailed"), process.ExitCode);
        }
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            // The user declined the prompt.
            return App.Text.Get("ElevationDeclined");
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return e.Message;
        }
    }

    /// <summary>Runs the pixel command with <paramref name="args"/> as an administrator, as
    /// <see cref="RunPixelElevated"/> does, and says how it ended with its exit code, which a run
    /// through the administrator prompt has in place of output.</summary>
    public static async Task<Pixel.Settings.Core.ElevatedRun> RunPixelElevatedForExitCode(IReadOnlyList<string> args)
    {
        var start = new ProcessStartInfo(ProcessPixelCliPath)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }
        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return new Pixel.Settings.Core.ElevatedRun(null, false, App.Text.Get("Problem_CliMissing"));
            }
            await process.WaitForExitAsync();
            return new Pixel.Settings.Core.ElevatedRun(process.ExitCode, false, null);
        }
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            // The user declined the prompt.
            return new Pixel.Settings.Core.ElevatedRun(null, true, null);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return new Pixel.Settings.Core.ElevatedRun(null, false, e.Message);
        }
    }

    /// <summary>Restarts the computer now, as Start's Restart does: programs with unsaved work
    /// may still ask, and Windows waits for them. Returns why it could not, or null.</summary>
    public static string? RestartComputer()
    {
        try
        {
            var shutdown = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
            using var process = Process.Start(new ProcessStartInfo(shutdown)
            {
                ArgumentList = { "/r", "/t", "0" },
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            return process is null ? shutdown : null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return e.Message;
        }
    }

    private static string ProcessPixelCliPath => Pixel.Settings.Core.ProcessPixelCli.Locate(AppContext.BaseDirectory);

    /// <summary>Ends this user's window manager in this session and starts it again, so it
    /// chooses its render GPU anew. Returns an error to show, or null.</summary>
    public static async Task<string?> RestartWindowManager()
    {
        var program = Path.Combine(App.InstallFolder, Pixel.Settings.Core.PixelNames.WindowManagerFileName);
        if (!File.Exists(program))
        {
            return string.Format(App.Text.Get("FolderMissingBody"), program);
        }
        var session = Process.GetCurrentProcess().SessionId;
        try
        {
            foreach (var running in Process.GetProcessesByName("pixel-wm"))
            {
                using (running)
                {
                    if (running.SessionId != session)
                    {
                        continue;
                    }
                    running.Kill();
                    await running.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }
            Process.Start(new ProcessStartInfo(program) { UseShellExecute = false, WorkingDirectory = App.InstallFolder });
            return null;
        }
        catch (Exception e)
        {
            return e.Message;
        }
    }

    /// <summary>The APK Installer, installed beside the settings app in the same folder.</summary>
    public static string ApkInstallerPath => Path.Combine(AppContext.BaseDirectory, Pixel.Settings.Core.PixelNames.ApkInstallerFileName);

    /// <summary>Opens the APK at <paramref name="apk"/> in the APK Installer, its own program
    /// with its own window and taskbar entry. Returns why it could not, or null.</summary>
    public static string? OpenApkInstaller(string apk)
    {
        try
        {
            Process.Start(new ProcessStartInfo(ApkInstallerPath) { ArgumentList = { "--install-apk", apk }, UseShellExecute = false });
            return null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return ApkInstallerPath + ": " + e.Message;
        }
    }
}

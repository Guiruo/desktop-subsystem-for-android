using System.Diagnostics;
using System.Text;

namespace Pixel.Settings.Core;

/// <summary>What one run of the pixel command printed.</summary>
public sealed record CliResult(int ExitCode, string Output, string Error);

/// <summary>Runs the pixel command. The app never speaks the local API itself: pixel does, and
/// prints its answer as JSON.</summary>
public interface IPixelCli
{
    Task<CliResult> RunAsync(IReadOnlyList<string> args, CancellationToken cancel = default);
}

/// <summary>Runs pixel.exe as a hidden child process.</summary>
public sealed class ProcessPixelCli : IPixelCli, ILogStream
{
    /// <summary>Runs pixel with <paramref name="args"/> and gives each line it prints as it comes,
    /// until it ends or <paramref name="cancel"/> stops it, which ends the process.</summary>
    public async IAsyncEnumerable<string> LinesAsync(
        IReadOnlyList<string> args,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancel)
    {
        var start = new ProcessStartInfo(_path)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new PixelException(Problem.CliMissing, $"{_path}: {e.Message}");
        }
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        using var stop = cancel.Register(() =>
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException)
            {
            }
        });
        while (!cancel.IsCancellationRequested)
        {
            string? line;
            try
            {
                line = await process.StandardOutput.ReadLineAsync(cancel).ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                yield break;
            }
            if (line is null)
            {
                break;
            }
            yield return line;
        }
        if (cancel.IsCancellationRequested)
        {
            yield break;
        }
        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(true);
        if (process.ExitCode != 0)
        {
            var detail = (await error.ConfigureAwait(true)).Trim();
            if (detail.StartsWith("pixel: ", StringComparison.Ordinal))
            {
                detail = detail[5..];
            }
            var problem = detail.Contains(PixelNames.ServiceUnreachableText, StringComparison.Ordinal)
                ? Problem.ServiceUnreachable
                : Problem.Refused;
            throw new PixelException(problem, detail.Length > 0 ? detail : $"pixel ended with code {process.ExitCode}");
        }
    }

    private readonly string _path;

    public ProcessPixelCli(string path)
    {
        _path = path;
    }

    /// <summary>Where pixel.exe is: PIXEL_CLI when it is set, then the program folder above the
    /// settings app's own folder (where the installer puts both), then the PATH.</summary>
    public static string Locate(string appFolder)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(PixelNames.CliEnvironmentVariable);
        if (!string.IsNullOrEmpty(fromEnvironment))
        {
            return fromEnvironment;
        }
        foreach (var candidate in new[]
                 {
                     Path.Combine(appFolder, "..", PixelNames.CliFileName),
                     Path.Combine(appFolder, PixelNames.CliFileName),
                 })
        {
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }
        return PixelNames.CliFileName;
    }

    public async Task<CliResult> RunAsync(IReadOnlyList<string> args, CancellationToken cancel = default)
    {
        var start = new ProcessStartInfo(_path)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new PixelException(Problem.CliMissing, $"{_path}: {e.Message}");
        }
        var output = process.StandardOutput.ReadToEndAsync(cancel);
        var error = process.StandardError.ReadToEndAsync(cancel);
        await process.WaitForExitAsync(cancel).ConfigureAwait(true);
        return new CliResult(process.ExitCode, (await output.ConfigureAwait(true)).Trim(),
            (await error.ConfigureAwait(true)).Trim());
    }
}

/// <summary>What kind of thing went wrong, so the page can say it in the user's language.
/// The detail is what pixel said, in English, for a bug report.</summary>
public enum Problem
{
    /// <summary>pixel.exe could not be started.</summary>
    CliMissing,
    /// <summary>pixel could not reach the Pixel service.</summary>
    ServiceUnreachable,
    /// <summary>The service refused or failed the request; the detail says why.</summary>
    Refused,
    /// <summary>pixel printed something that is not the expected JSON.</summary>
    Unreadable,
}

public sealed class PixelException : Exception
{
    public Problem Problem { get; }

    public PixelException(Problem problem, string detail) : base(detail)
    {
        Problem = problem;
    }
}

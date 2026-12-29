using Xunit;

namespace Pixel.Settings.Core.Tests;

/// <summary>The APK Installer's own memory, on the settings app's rules: it gives its
/// memory back while minimised or hidden, and compacts the heap after a step.</summary>
public class Nfr1ApkInstallerMemoryTests
{
    private static string Read(params string[] parts)
    {
        var inSettings = Path.Combine(parts);
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            foreach (var root in new[] { dir.FullName, Path.Combine(dir.FullName, "host", "platform", "windows", "settings") })
            {
                var path = Path.Combine(root, inSettings);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }
        }
        throw new FileNotFoundException(inSettings);
    }


    [Fact]
    public void Nfr1_a_minimised_or_hidden_apk_installer_gives_its_memory_back()
    {
        // The settings app's trim, linked in, not a copy.
        Assert.Contains(@"<Compile Include=""..\PixelSettings\WorkingSetTrim.cs""", Read("PixelApkInstaller", "PixelApkInstaller.csproj"));
        Assert.Contains("Pixel.Settings.WorkingSetTrim.Attach(this)", Read("PixelApkInstaller", "InstallerWindow.xaml.cs"));
        Assert.True(MemoryTrim.After(WindowChange.Minimized).EmptyWorkingSet);
    }

    [Fact]
    public void Nfr1_the_apk_installer_compacts_the_heap_after_a_step_is_left()
    {
        var window = Read("PixelApkInstaller", "InstallerWindow.xaml.cs");
        Assert.Contains("_shownPage is { } shown && shown != page", window);
        Assert.Contains("Pixel.Settings.WorkingSetTrim.PageLeft(this)", window);
        Assert.True(MemoryTrim.After(WindowChange.PageLeft).CompactHeap);
    }



    [Fact]
    public void Nfr1_the_apk_installer_runs_with_the_settings_apps_runtime_options()
    {
        var project = System.Xml.Linq.XDocument.Parse(Read("PixelApkInstaller", "PixelApkInstaller.csproj"));
        string? Property(string name) => (string?)project.Descendants(name).SingleOrDefault();
        string? Option(string name) => project.Descendants("RuntimeHostConfigurationOption")
            .Where(o => (string?)o.Attribute("Include") == name)
            .Select(o => (string?)o.Attribute("Value")).SingleOrDefault();
        Assert.Equal("false", Property("ServerGarbageCollection"));
        Assert.Equal("false", Property("ConcurrentGarbageCollection"));
        Assert.Equal("false", Property("TieredPGO"));
        Assert.Equal("false", Property("TieredCompilation"));
        Assert.Equal("5", Option("System.GC.ConserveMemory"));
        Assert.Equal("true", Option("System.Globalization.UseNls"));
    }
}

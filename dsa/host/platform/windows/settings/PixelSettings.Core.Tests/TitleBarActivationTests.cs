using System.Xml.Linq;
using Pixel.Settings.Core;
using Xunit;

namespace Pixel.Settings.Core.Tests;

/// <summary>The settings window and the APK Installer draw their own title bars. These show
/// whether the window has the focus as the title bars Windows draws do: full strength on the
/// backdrop or the accent colour while active, dimmed on the backdrop while not, and the high
/// contrast theme's caption colours.</summary>
public class TitleBarActivationTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string FilePath(string app, string file)
    {
        // The tests run from dsa/target/settings/..., outside the source tree, so each folder
        // above is tried both as the settings folder and as the repository's dsa folder.
        string[] relative = { Path.Combine(app, file),
            Path.Combine("host", "platform", "windows", "settings", app, file) };
        string? found = null;
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null && found is null; dir = dir.Parent)
        {
            found = relative.Select(r => Path.Combine(dir.FullName, r)).FirstOrDefault(File.Exists);
        }
        Assert.True(found is not null, file + " was not found above " + AppContext.BaseDirectory);
        return found!;
    }

    private static XDocument Xaml(string app, string file) => XDocument.Load(FilePath(app, file));

    private static Dictionary<string, string?> Setters(XElement parent) => parent.Elements(Wpf + "Setter")
        .ToDictionary(s => (string)s.Attribute("Property")!, s => (string?)s.Attribute("Value"));

    [Theory]
    [InlineData("PixelApkInstaller", "InstallerWindow")]
    [InlineData("PixelSettings", "MainWindow")]
    public void Fr17_the_title_bar_follows_the_windows_activation(string app, string window)
    {
        // Each window draws its own title bar (icon and title in a 40 px row) and the
        // shared frame colours the caption buttons for the window's activation and
        // dims the title while another window has the focus.
        var doc = Xaml(app, window + ".xaml");
        var bar = doc.Descendants().Single(e => (string?)e.Attribute(X + "Name") == "TitleBar");
        Assert.Equal("0", (string?)bar.Attribute("Grid.Row"));
        Assert.NotNull(doc.Descendants().SingleOrDefault(e => (string?)e.Attribute(X + "Name") == "TitleBarIcon"));
        Assert.NotNull(doc.Descendants().SingleOrDefault(e => (string?)e.Attribute(X + "Name") == "TitleBarTitle"));
        var code = File.ReadAllText(FilePath(app, window + ".xaml.cs"));
        Assert.Contains("WindowChrome.Setup(this, TitleBar,", code);
        Assert.Contains("TitleBarTitle.Opacity = active ? 1 : 0.5;", code);
        Assert.Contains("TitleBarIcon.Opacity = active", code);
        Assert.Contains("DimmedIconOpacity", code);
        // The frame applies the look on every activation and extends the content
        // into the title bar over the Mica.
        var chrome = File.ReadAllText(FilePath("PixelSettings", "WindowChrome.cs"));
        Assert.Contains("window.Activated +=", chrome);
        Assert.Contains("TitleBarActivation.Apply(window, active);", chrome);
        Assert.Contains("window.ExtendsContentIntoTitleBar = true;", chrome);
        Assert.Contains("window.SetTitleBar(titleBar);", chrome);
        var colours = File.ReadAllText(FilePath("PixelSettings", "TitleBarActivation.cs"));
        foreach (var part in new[] { "TitleBarLook.For(ReadSystem())", "titleBar.BackgroundColor",
            "titleBar.InactiveBackgroundColor", "titleBar.ButtonForegroundColor",
            "titleBar.ButtonInactiveForegroundColor", "ColorPrevalence", "AccentColor" })
        {
            Assert.Contains(part, colours);
        }
    }

    [Fact]
    public void Fr17_the_installer_builds_the_settings_apps_title_bar()
    {
        var project = Xaml("PixelApkInstaller", "PixelApkInstaller.csproj");
        foreach (var file in new[] { "TitleBarActivation.cs", "WindowChrome.cs" })
        {
            Assert.Contains(project.Descendants("Compile"),
                e => (string?)e.Attribute("Include") == "..\\PixelSettings\\" + file);
        }
    }

    [Fact]
    public void Fr17_the_settings_title_bar_icon_dims_with_its_title()
    {
        var icon = Xaml("PixelSettings", "MainWindow.xaml").Descendants()
            .Single(e => (string?)e.Attribute(X + "Name") == "TitleBarIcon");
        Assert.Equal("16", (string?)icon.Attribute("Width"));
        var code = File.ReadAllText(FilePath("PixelSettings", "MainWindow.xaml.cs"));
        Assert.Contains("TitleBarTitle.Opacity = active ? 1 : 0.5;", code);
        Assert.Contains("Pixel.Settings.Core.TitleBarLook.DimmedIconOpacity", code);
    }

    [Fact]
    public void Fr17_the_installer_icon_tile_follows_the_windows_activation_and_theme()
    {
        // The tile stayed the same flat grey whether the window had the focus or not, which
        // looked dull while it was active. It is lifted while active and dimmed while
        // not; the window swaps its colours on activation. The app is light Mica only,
        // so one pair of colours serves.
        var tile = Xaml("PixelApkInstaller", "InstallerWindow.xaml").Descendants()
            .Single(e => (string?)e.Attribute(X + "Name") == "AppIconTile");
        Assert.Equal("{StaticResource AppIconTile}", (string?)tile.Attribute("Style"));
        Assert.Null(tile.Attribute("Background"));
        Assert.Null(tile.Attribute("BorderBrush"));

        var app = Xaml("PixelApkInstaller", "App.xaml");
        var style = app.Descendants(Wpf + "Style").Single(s => (string?)s.Attribute(X + "Key") == "AppIconTile");
        Assert.Equal("Border", (string?)style.Attribute("TargetType"));
        var active = Setters(style);
        Assert.Equal("{ThemeResource AppIconTileActiveBackground}", active["Background"]);
        Assert.Equal("{ThemeResource AppIconTileActiveBorder}", active["BorderBrush"]);

        var brushes = app.Descendants(Wpf + "SolidColorBrush").Where(b => b.Attribute(X + "Key") is not null)
            .ToDictionary(b => (string)b.Attribute(X + "Key")!, b => (string?)b.Attribute("Color"));
        foreach (var key in new[] { "AppIconTileActiveBackground", "AppIconTileActiveBorder",
            "AppIconTileInactiveBackground", "AppIconTileInactiveBorder" })
        {
            Assert.True(brushes.ContainsKey(key), key + " is not defined");
        }
        Assert.NotEqual(brushes["AppIconTileInactiveBackground"], brushes["AppIconTileActiveBackground"]);
        Assert.NotEqual("Transparent", brushes["AppIconTileActiveBorder"]);
        Assert.Equal("#E6E6E6", brushes["AppIconTileInactiveBackground"]);

        var code = File.ReadAllText(FilePath("PixelApkInstaller", "InstallerWindow.xaml.cs"));
        Assert.Contains("active ? \"AppIconTileActiveBackground\" : \"AppIconTileInactiveBackground\"", code);
        Assert.Contains("active ? \"AppIconTileActiveBorder\" : \"AppIconTileInactiveBorder\"", code);
    }

    private static TitleBarSystem Reported(bool highContrast = false, bool accentOn = false, uint? accent = null,
        uint? inactiveAccent = null) =>
        new(highContrast, accentOn, accent, inactiveAccent, 0xFF1AEBFF, 0xFF000000, 0xFF000000, 0xFF3FF23F);

    [Fact]
    public void Fr17_by_default_the_bar_is_the_backdrop_and_only_the_title_dims()
    {
        // The accent colour is set but not shown on title bars.
        var look = TitleBarLook.For(Reported(accent: 0xFF0078D4));
        Assert.Null(look.ActiveFill);
        Assert.Null(look.ActiveText);
        Assert.Null(look.InactiveFill);
        Assert.Null(look.InactiveText);
        Assert.Equal(TitleBarLook.DimmedIconOpacity, look.InactiveIconOpacity);
        Assert.True(look.InactiveIconOpacity < 1);
    }

    [Theory]
    // Windows' default blue and a dark green take white; a yellow and a light pink take black.
    [InlineData(0xFF0078D4u, 0xFFFFFFFFu)]
    [InlineData(0xFF107C10u, 0xFFFFFFFFu)]
    [InlineData(0xFFFFB900u, 0xFF000000u)]
    [InlineData(0xFFF7C6E0u, 0xFF000000u)]
    public void Fr17_accent_on_title_bars_fills_the_active_bar_with_readable_text(uint accent, uint text)
    {
        var look = TitleBarLook.For(Reported(accentOn: true, accent: accent));
        Assert.Equal(accent, look.ActiveFill);
        Assert.Equal(text, look.ActiveText);
        // Inactive, the bar goes back to the backdrop with the dimmed title.
        Assert.Null(look.InactiveFill);
        Assert.Null(look.InactiveText);
    }

    [Fact]
    public void Fr17_an_inactive_accent_colour_fills_the_inactive_bar_with_a_dimmed_title()
    {
        var look = TitleBarLook.For(Reported(accentOn: true, accent: 0xFF0078D4, inactiveAccent: 0xFF2B2B2B));
        Assert.Equal(0xFF2B2B2Bu, look.InactiveFill);
        Assert.Equal(0x5CFFFFFFu, look.InactiveText);
    }

    [Fact]
    public void Fr17_high_contrast_takes_the_themes_caption_colours_and_dims_nothing()
    {
        var look = TitleBarLook.For(Reported(highContrast: true, accentOn: true, accent: 0xFF0078D4));
        Assert.Equal(0xFF1AEBFFu, look.ActiveFill);
        Assert.Equal(0xFF000000u, look.ActiveText);
        Assert.Equal(0xFF000000u, look.InactiveFill);
        Assert.Equal(0xFF3FF23Fu, look.InactiveText);
        Assert.Equal(1, look.InactiveIconOpacity);
    }

    [Fact]
    public void Fr17_dwm_accent_colours_are_read_as_abgr()
    {
        // Windows' default blue, #0078D4, as DWM's AccentColor stores it.
        Assert.Equal(0xFF0078D4u, TitleBarLook.FromAbgr(0xFFD47800u));
    }
}

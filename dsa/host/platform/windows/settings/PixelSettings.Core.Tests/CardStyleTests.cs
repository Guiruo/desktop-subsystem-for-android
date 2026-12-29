using System.Text.RegularExpressions;
using Xunit;
using System.Xml.Linq;

namespace Pixel.Settings.Core.Tests;

/// <summary>The settings cards are drawn by templates in App.xaml. A card template that loses
/// its fill or its border leaves the header and the control floating on the page, so the
/// styles must set both from the theme's card brushes and the templates must draw them.</summary>
public class CardStyleTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static XDocument AppXaml() => Xaml("App.xaml");

    private static XDocument Xaml(string file)
    {
        // The tests run from dsa/target/settings/..., outside the source tree, so each folder
        // above is tried both as the settings folder and as the repository's dsa folder.
        string[] relative = { Path.Combine("PixelSettings", file),
            Path.Combine("host", "platform", "windows", "settings", "PixelSettings", file) };
        string? found = null;
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null && found is null; dir = dir.Parent)
        {
            found = relative.Select(r => Path.Combine(dir.FullName, r)).FirstOrDefault(File.Exists);
        }
        Assert.True(found is not null, file + " was not found above " + AppContext.BaseDirectory);
        return XDocument.Load(found!);
    }

    [Theory]
    [InlineData("ui:CardControl")]
    [InlineData("ui:CardAction")]
    public void Fr17_a_settings_card_has_the_card_fill_and_border(string type)
    {
        var style = AppXaml().Descendants(Wpf + "Style")
            .SingleOrDefault(s => (string?)s.Attribute("TargetType") == type);
        Assert.True(style is not null, $"App.xaml has no style for {type}");

        string? Setter(string property) => style!.Elements(Wpf + "Setter")
            .FirstOrDefault(s => (string?)s.Attribute("Property") == property)?.Attribute("Value")?.Value;

        Assert.Equal("{ThemeResource CardBackgroundFillColorDefaultBrush}", Setter("Background"));
        Assert.Equal("{ThemeResource CardStrokeColorDefaultBrush}", Setter("BorderBrush"));
        Assert.Equal("1", Setter("BorderThickness"));

        var border = style!.Descendants(Wpf + "ControlTemplate").Single()
            .Descendants(Wpf + "Border").First();
        Assert.Equal("{TemplateBinding Background}", (string?)border.Attribute("Background"));
        Assert.Equal("{TemplateBinding BorderBrush}", (string?)border.Attribute("BorderBrush"));
        Assert.Equal("{TemplateBinding BorderThickness}", (string?)border.Attribute("BorderThickness"));
        Assert.Equal("{StaticResource CardCornerRadius}", (string?)border.Attribute("CornerRadius"));
        Assert.Equal("4", Resource("CardCornerRadius"));
    }

    // A Semibold family name in the list also turns Korean and Chinese into Bold, so both apps
    // must replace the strong fonts with the regular ones when they run in those languages; and
    // Japanese and Chinese take their own fonts before Malgun Gothic. Both follow the language
    // the string tables are read in.
    [Theory]
    [InlineData("PixelSettings")]
    [InlineData("PixelApkInstaller")]
    public void Fr17_korean_and_chinese_replace_the_strong_fonts_with_the_regular_ones(string app)
    {
        var code = File.ReadAllText(XamlPath(app, "App.xaml.cs"));
        Assert.Contains("var language = UiLanguage.Resolve(", code);
        Assert.Contains("UiFonts.For(language)", code);
        Assert.Contains("Resources[\"TextFont\"] = new FontFamily(fonts.Text)", code);
        Assert.Contains("if (UiFonts.HasNoSemibold(language))", code);
        Assert.Contains("Resources[\"StrongTextFont\"] = Resources[\"TextFont\"]", code);
        Assert.Contains("Resources[\"StrongDisplayFont\"] = Resources[\"DisplayFont\"]", code);
        Assert.DoesNotContain("TwoLetterISOLanguageName", code);
        // The strong fonts follow the language's own lists, so they are replaced after them.
        Assert.True(code.IndexOf("UiFonts.For(language)", StringComparison.Ordinal)
            < code.IndexOf("UiFonts.HasNoSemibold(language)", StringComparison.Ordinal));
    }

    // Malgun Gothic has Regular, Semilight and Bold. A weight of Medium or more on a style turns
    // Korean text into Bold.
    [Theory]
    [InlineData("PixelSettings", "PageTitle")]
    [InlineData("PixelSettings", "CardValueSubtitle")]
    [InlineData("PixelSettings", "SectionHeader")]
    [InlineData("PixelSettings", "CardTitle")]
    [InlineData("PixelApkInstaller", "AppNameText")]
    [InlineData("PixelApkInstaller", "SectionHeader")]
    public void Fr17_a_title_style_never_uses_a_weight_korean_text_renders_bold(string app, string key)
    {
        var doc = AppXamlOf(app);
        var style = doc.Descendants(Wpf + "Style").Single(s => (string?)s.Attribute(X + "Key") == key);
        var weight = Setter(style, "FontWeight");
        Assert.True(weight == "Normal",
            $"{app} style {key} has FontWeight {weight}; Malgun Gothic would draw Korean text in Bold");
    }

    [Fact]
    public void Fr17_no_settings_xaml_sets_a_weight_korean_text_renders_bold()
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(XamlPath("PixelSettings", "App.xaml")))!;
        string[] heavy = { "\"Medium\"", "\"SemiBold\"", "\"DemiBold\"", "\"Bold\"", "\"ExtraBold\"", "\"Black\"" };
        foreach (var file in Directory.GetFiles(Path.Combine(root, "PixelSettings"), "*.xaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "PixelApkInstaller"), "*.xaml", SearchOption.AllDirectories)))
        {
            var text = File.ReadAllText(file);
            Assert.False(heavy.Any(h => text.Contains("FontWeight=" + h) || text.Contains("Property=\"FontWeight\" Value=" + h)),
                file + " sets a heavy FontWeight; Malgun Gothic would draw Korean text in Bold");
            Assert.False(text.Contains("{StaticResource BodyStrong}"),
                file + " uses the library's BodyStrong style, which is SemiBold; use SectionHeader");
        }
    }

    private static string XamlPath(string app, string file)
    {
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

    private static XDocument AppXamlOf(string app) => XDocument.Load(XamlPath(app, "App.xaml"));

    private static XElement KeyedStyle(string key) => AppXaml().Descendants(Wpf + "Style")
        .Single(s => (string?)s.Attribute(X + "Key") == key);

    private static XElement TypedStyle(string type) => AppXaml().Descendants(Wpf + "Style")
        .Single(s => (string?)s.Attribute("TargetType") == type);

    private static string? Setter(XElement style, string property) => style.Elements(Wpf + "Setter")
        .FirstOrDefault(s => (string?)s.Attribute("Property") == property)?.Attribute("Value")?.Value;

    private static string? Resource(string key) => AppXaml().Root!.Descendants()
        .FirstOrDefault(e => (string?)e.Attribute(X + "Key") == key && !e.HasElements)?.Value;

    [Theory]
    // The WinUI type ramp: Title, Subtitle, Body Strong, Body, Caption. The strong ones get
    // their Latin weight from a Semibold face, not from FontWeight.
    [InlineData("PageTitle", "28", "36", "Normal")]
    [InlineData("CardValueSubtitle", "20", "28", "Normal")]
    [InlineData("SectionHeader", "14", "20", "Normal")]
    [InlineData("CardTitle", "14", "20", "Normal")]
    [InlineData("CardDescription", "12", "16", "Normal")]
    public void Fr17_text_follows_the_windows_type_ramp(string key, string size, string line, string weight)
    {
        var style = KeyedStyle(key);
        Assert.Equal(size, Setter(style, "FontSize"));
        Assert.Equal(line, Setter(style, "LineHeight"));
        Assert.Equal(weight, Setter(style, "FontWeight"));
    }

    [Fact]
    public void Fr17_a_section_header_sits_30_px_below_the_cards_above_it()
    {
        Assert.Equal("1,30,0,6", Setter(KeyedStyle("SectionHeader"), "Margin"));
    }

    [Theory]
    [InlineData("ui:CardControl")]
    [InlineData("ui:CardAction")]
    public void Fr17_a_settings_card_has_the_toolkit_metrics(string type)
    {
        var style = TypedStyle(type);
        Assert.Equal("16", Setter(style, "Padding"));
        Assert.Equal("68", Setter(style, "MinHeight"));
        var icon = style.Descendants(Wpf + "ContentPresenter").Single(e => (string?)e.Attribute(X + "Name") == "IconPresenter");
        Assert.Equal("Segoe Fluent Icons", (string?)icon.Attribute("FontFamily"));
        Assert.Equal("20", (string?)icon.Attribute("FontSize"));
        Assert.Equal("2,0,20,0", (string?)icon.Attribute("Margin"));
    }

    [Fact]
    public void Fr17_a_card_control_puts_its_control_24_px_after_the_header()
    {
        // The control sits in the card's right column, 24 px after the header, against
        // the card's right edge; the header takes what is left.
        var presenter = TypedStyle("ui:CardControl").Descendants(Wpf + "ContentPresenter")
            .Single(e => (string?)e.Attribute("Content") == "{TemplateBinding Content}");
        Assert.Equal("2", (string?)presenter.Attribute("Grid.Column"));
        Assert.Equal("24,0,0,0", (string?)presenter.Attribute("Margin"));
        Assert.Equal("Right", (string?)presenter.Attribute("HorizontalAlignment"));
    }

    [Fact]
    public void Fr17_a_clickable_card_has_a_13_px_chevron_14_px_after_the_header()
    {
        var chevron = TypedStyle("ui:CardAction").Descendants().Single(e => (string?)e.Attribute(X + "Name") == "ChevronIcon");
        Assert.Equal("13", (string?)chevron.Attribute("FontSize"));
        Assert.Equal("14,0,0,0", (string?)chevron.Attribute("Margin"));
    }

    [Fact]
    public void Fr17_buttons_are_at_least_120_px_wide()
    {
        Assert.Equal("120", Setter(TypedStyle("Button"), "MinWidth"));
    }

    [Theory]
    // Every native control the app restyles is based on WinUI's own style for it, so it
    // keeps the native template and states; the app's own cards carry their templates
    // in App.xaml instead (the tests above).
    [InlineData("Button", "DefaultButtonStyle")]
    [InlineData("TextBox", "DefaultTextBoxStyle")]
    [InlineData("ComboBox", "DefaultComboBoxStyle")]
    [InlineData("CheckBox", "DefaultCheckBoxStyle")]
    [InlineData("ToggleButton", "DefaultToggleButtonStyle")]
    [InlineData("HyperlinkButton", "DefaultHyperlinkButtonStyle")]
    [InlineData("InfoBar", "DefaultInfoBarStyle")]
    [InlineData("Expander", "DefaultExpanderStyle")]
    public void Fr17_a_restyled_control_is_based_on_the_library_style(string type, string libraryStyle)
    {
        Assert.Equal("{StaticResource " + libraryStyle + "}", (string?)TypedStyle(type).Attribute("BasedOn"));
    }

    [Fact]
    public void Fr17_a_button_keeps_the_library_template()
    {
        Assert.DoesNotContain(TypedStyle("Button").Elements(Wpf + "Setter"),
            s => (string?)s.Attribute("Property") == "Template");
    }

    [Fact]
    public void Fr17_no_style_is_based_on_its_own_type_key()
    {
        // A style so based loses the library's setters, and a button then draws as a Win32 button.
        var offenders = AppXaml().Descendants(Wpf + "Style")
            .Where(s => ((string?)s.Attribute("BasedOn"))?.Contains("x:Type") == true)
            .Select(s => (string?)s.Attribute("TargetType"))
            .ToList();
        Assert.True(offenders.Count == 0,
            "App.xaml bases these styles on a type key, not on the library's named style: "
            + string.Join(", ", offenders));
    }

    [Fact]
    public void Fr17_text_boxes_and_combo_boxes_are_32_px_high()
    {
        // WinUI's own text and combo boxes are 32 px high; the app's styles set only
        // their font and alignment, never a height of their own.
        foreach (var type in new[] { "TextBox", "ComboBox" })
        {
            var style = TypedStyle(type);
            Assert.Null(Setter(style, "Height"));
            Assert.Null(Setter(style, "MinHeight"));
            Assert.Equal("{ThemeResource TextFont}", Setter(style, "FontFamily"));
        }
    }

    [Fact]
    public void Fr17_a_toggle_switch_puts_on_and_off_left_of_the_switch()
    {
        // The pages' switch wraps WinUI's, whose template puts the on/off words left of
        // the switch; the wrapper gives it those words in the app's language.
        var controls = File.ReadAllText(XamlPath("PixelSettings", "Controls.cs"));
        Assert.Contains("new Microsoft.UI.Xaml.Controls.ToggleSwitch", controls);
        Assert.Contains("OnContent = App.Text.Get(\"Toggle.On\")", controls);
        Assert.Contains("OffContent = App.Text.Get(\"Toggle.Off\")", controls);
    }

    [Fact]
    public void Fr17_every_theme_resource_in_the_app_styles_exists()
    {
        // A ThemeResource key WinUI cannot find leaves the property at its default, and
        // a state that only that key paints never shows. Every key App.xaml names is
        // either its own or one of WinUI's theme brushes.
        string[] winUi =
        {
            "AccentTextFillColorPrimaryBrush", "CardBackgroundFillColorDefaultBrush",
            "CardBackgroundFillColorDisabledBrush", "CardBackgroundFillColorSecondaryBrush",
            "CardStrokeColorDefaultBrush", "FocusStrokeColorOuterBrush",
            "SubtleFillColorSecondaryBrush", "SubtleFillColorTertiaryBrush",
            "TextFillColorPrimaryBrush", "TextFillColorSecondaryBrush",
        };
        var app = AppXaml();
        var own = app.Descendants().Select(e => (string?)e.Attribute(X + "Key")).OfType<string>().ToHashSet();
        var missing = app.Descendants().SelectMany(e => e.Attributes())
            .SelectMany(a => Regex.Matches(a.Value, @"\{ThemeResource (\w+)\}").Select(m => m.Groups[1].Value))
            .Distinct()
            .Where(key => !own.Contains(key) && !winUi.Contains(key))
            .ToList();
        Assert.True(missing.Count == 0,
            "App.xaml uses theme resource keys that neither it nor WinUI defines: " + string.Join(", ", missing));
        // No WPF DynamicResource survives in the styles.
        Assert.DoesNotContain(app.Descendants().SelectMany(e => e.Attributes()),
            a => a.Value.Contains("{DynamicResource", StringComparison.Ordinal));
    }

    [Fact]
    public void Fr17_an_on_switch_takes_the_accent_fill_from_the_library_style()
    {
        // WinUI's switch fills its on state with the system accent, which App.xaml sets
        // to Pixel's green; nothing paints the switch another colour.
        Assert.Equal("#1C8A5C", Resource("SystemAccentColor"));
        var controls = File.ReadAllText(XamlPath("PixelSettings", "Controls.cs"));
        Assert.DoesNotContain("Background =", controls);
    }

    [Fact]
    public void Fr17_pages_are_at_most_1000_px_wide_and_36_px_from_the_edges_by_default()
    {
        Assert.Equal("1000", Resource("PageMaxWidth"));
        Assert.Equal("36,16,36,20", Resource("PageHeaderMargin"));
        Assert.Equal("36,0,36,24", Resource("PageContentMargin"));
        Assert.Equal("{ThemeResource PageContentMargin}", Setter(KeyedStyle("PageContent"), "Margin"));
        Assert.Equal("{ThemeResource PageHeaderMargin}", Setter(KeyedStyle("PageHeader"), "Margin"));
    }

    private static XElement Named(XDocument doc, string name) =>
        doc.Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

    private static double[] Thickness(string? value) => value!.Split(',').Select(double.Parse).ToArray();

    [Fact]
    public void Fr17_the_navigation_pane_has_no_back_button()
    {
        var window = Xaml("MainWindow.xaml");
        var nav = window.Descendants(Wpf + "NavigationView").Single();
        Assert.Equal("Collapsed", (string?)nav.Attribute("IsBackButtonVisible"));
        Assert.Equal("False", (string?)nav.Attribute("IsSettingsVisible"));
        Assert.Equal("Left", (string?)nav.Attribute("PaneDisplayMode"));
    }

    [Fact]
    public void Fr17_the_title_bar_lines_up_with_the_navigation_pane()
    {
        var window = Xaml("MainWindow.xaml");
        // The title bar is the window's first row, 40 px, its icon 16 px from the edge
        // and its title 12 px after the icon, both centred on the row.
        var bar = Named(window, "TitleBar");
        Assert.Equal("0", (string?)bar.Attribute("Grid.Row"));
        Assert.Equal(16, Thickness((string?)bar.Attribute("Padding"))[0]);
        var icon = Named(window, "TitleBarIcon");
        Assert.Equal("16", (string?)icon.Attribute("Width"));
        Assert.Equal("16", (string?)icon.Attribute("Height"));
        var title = Named(window, "TitleBarTitle");
        Assert.Equal(12, Thickness((string?)title.Attribute("Margin"))[0]);
        Assert.Equal("12", (string?)title.Attribute("FontSize"));
        // The pane under it opens to its designed width and closes to the icon column.
        var nav = window.Descendants(Wpf + "NavigationView").Single();
        Assert.Equal("264", (string?)nav.Attribute("OpenPaneLength"));
        Assert.Equal("48", (string?)nav.Attribute("CompactPaneLength"));
    }

    [Fact]
    public void Fr17_the_pane_and_the_page_start_right_under_the_title_bar()
    {
        var window = Xaml("MainWindow.xaml");
        // Title bar, then the install bar, then the navigation: a closed InfoBar
        // collapses itself in WinUI, so it leaves no gap between bar and pane.
        Assert.Equal("0", (string?)Named(window, "TitleBar").Attribute("Grid.Row"));
        var install = Named(window, "InstallBar");
        Assert.Equal("1", (string?)install.Attribute("Grid.Row"));
        Assert.Equal("{Binding IsOpen, Mode=TwoWay}", (string?)install.Attribute("IsOpen"));
        Assert.Equal("2", (string?)window.Descendants(Wpf + "NavigationView").Single().Attribute("Grid.Row"));
    }

    [Fact]
    public void Fr17_navigation_items_have_task_managers_spacing_and_selection()
    {
        // WinUI's NavigationViewItem keeps its native spacing and selection pill; the
        // app colours the selected and hovered item in its own green tints, and the
        // indicator takes the accent.
        Assert.Equal("#1C8A5C", Resource("SystemAccentColor"));
        string? Brush(string key) => AppXaml().Descendants(Wpf + "SolidColorBrush")
            .FirstOrDefault(e => (string?)e.Attribute(X + "Key") == key)?.Attribute("Color")?.Value;
        Assert.Equal("#E2F1E9", Brush("NavigationViewItemBackgroundSelected"));
        Assert.Equal("#EEF6F1", Brush("NavigationViewItemBackgroundPointerOver"));
        Assert.Equal("#D3E9DC", Brush("NavigationViewItemBackgroundPressed"));
    }

    [Fact]
    public void Fr17_the_window_keeps_its_pane_width_and_backdrop()
    {
        var window = Xaml("MainWindow.xaml");
        Assert.Equal("264", (string?)window.Descendants(Wpf + "NavigationView").Single().Attribute("OpenPaneLength"));
        // Light Mica behind everything, from the frame both windows share.
        var code = File.ReadAllText(XamlPath("PixelSettings", "MainWindow.xaml.cs"));
        Assert.Contains("WindowChrome.Setup(this, TitleBar,", code);
        var chrome = File.ReadAllText(XamlPath("PixelSettings", "WindowChrome.cs"));
        Assert.Contains("new MicaBackdrop { Kind = MicaKind.Base }", chrome);
        Assert.Contains("window.ExtendsContentIntoTitleBar = true;", chrome);
    }
}

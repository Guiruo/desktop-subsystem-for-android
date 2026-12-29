using System.Xml.Linq;
using Xunit;

namespace Pixel.Settings.Core.Tests;

/// <summary>Every card in a section sits the same distance from its neighbours, with the same
/// padding inside. The spacing used to be written on each card, and a closed notice bar kept the
/// 4 px its page gave it: in the Widevine section two closed bars put 12 px between the Widevine
/// card and the cards under it, where every other gap is 4 px, and a card and two bars set their
/// own spacing (0,16,0,0, 0,8,0,0 and 0,0,0,8). Now the styles in App.xaml own the padding, the
/// height and the spacing, and a page that sets its own fails here.</summary>
public class CardSpacingTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly XNamespace Ui = "using:Pixel.Settings.Controls";

    /// <summary>The kinds of box a settings page stacks: cards, a card that opens, notice bars.</summary>
    private static readonly string[] Boxes = { "CardControl", "CardAction", "CardExpander", "InfoBar" };

    /// <summary>What only the shared style may set on such a box.</summary>
    private static readonly string[] Owned = { "Margin", "Padding", "MinHeight", "Height", "MaxHeight", "Style", "Template" };

    private static string SettingsApp()
    {
        // The tests run from dsa/target/settings/..., outside the source tree, so each folder
        // above is tried both as the settings folder and as the repository's dsa folder.
        string[] relative = { "PixelSettings", Path.Combine("host", "platform", "windows", "settings", "PixelSettings") };
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var found = relative.Select(r => Path.Combine(dir.FullName, r))
                .FirstOrDefault(d => File.Exists(Path.Combine(d, "App.xaml")) && File.Exists(Path.Combine(d, "PixelSettings.csproj")));
            if (found is not null)
            {
                return found;
            }
        }
        Assert.Fail("the settings app's source was not found above " + AppContext.BaseDirectory);
        return "";
    }

    private static XDocument AppXaml() => XDocument.Load(Path.Combine(SettingsApp(), "App.xaml"));

    /// <summary>Every XAML file of the settings app but App.xaml, which holds the styles.</summary>
    private static IEnumerable<(string file, XDocument doc)> Views() =>
        Directory.GetFiles(SettingsApp(), "*.xaml", SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                && Path.GetFileName(file) != "App.xaml")
            .Select(file => (Path.GetFileName(file), XDocument.Load(file)));

    private static XElement TypedStyle(string type) => AppXaml().Descendants(Wpf + "Style")
        .Single(s => (string?)s.Attribute("TargetType") == type && s.Attribute(X + "Key") is null);

    private static string? Setter(XElement style, string property) => style.Elements(Wpf + "Setter")
        .FirstOrDefault(s => (string?)s.Attribute("Property") == property)?.Attribute("Value")?.Value;

    [Fact]
    public void Fr17_cards_are_4_px_apart_by_one_shared_value()
    {
        var spacing = AppXaml().Root!.Descendants(Wpf + "Thickness")
            .SingleOrDefault(e => (string?)e.Attribute(X + "Key") == "CardSpacing");
        Assert.True(spacing is not null, "App.xaml has no CardSpacing");
        Assert.Equal("0,0,0,4", spacing!.Value);
    }

    [Theory]
    [InlineData("ui:CardControl")]
    [InlineData("ui:CardAction")]
    [InlineData("Expander")]
    [InlineData("InfoBar")]
    public void Fr17_a_card_or_notice_bar_takes_its_spacing_from_its_style(string type)
    {
        Assert.Equal("{StaticResource CardSpacing}", Setter(TypedStyle(type), "Margin"));
    }

    [Fact]
    public void Fr17_a_card_expander_is_based_on_the_library_style()
    {
        // The card expander takes WinUI's Expander style and template whole; its class
        // only puts the icon into the header.
        Assert.Equal("{StaticResource DefaultExpanderStyle}", (string?)TypedStyle("Expander").Attribute("BasedOn"));
        var controls = File.ReadAllText(Path.Combine(SettingsApp(), "Controls.cs"));
        Assert.Contains("class CardExpander : Expander", controls);
        Assert.Contains("DefaultStyleKey = typeof(Expander);", controls);
    }

    [Fact]
    public void Fr17_a_closed_notice_bar_takes_no_room()
    {
        // WinUI's InfoBar collapses itself while closed, margin and all, so the app
        // keeps its native template and only gives it the cards' spacing.
        var bar = TypedStyle("InfoBar");
        Assert.Equal("{StaticResource DefaultInfoBarStyle}", (string?)bar.Attribute("BasedOn"));
        Assert.Equal("{StaticResource CardSpacing}", Setter(bar, "Margin"));
        Assert.Null(Setter(bar, "Template"));
        Assert.Null(Setter(bar, "Visibility"));
    }

    [Fact]
    public void Fr17_no_page_sets_a_card_or_notice_bar_spacing_padding_or_height_of_its_own()
    {
        var views = Views().ToList();
        Assert.Contains(views, v => v.file == "AdvancedPage.xaml");
        var offenders = new List<string>();
        foreach (var (file, doc) in views)
        {
            foreach (var box in doc.Descendants().Where(e => Boxes.Contains(e.Name.LocalName)
                && (e.Name.Namespace == Ui || e.Name.Namespace == Wpf)))
            {
                // The install bar is the window's, above the page, and lines up with the page
                // header through the header's own margin resource.
                if (file == "MainWindow.xaml" && (string?)box.Attribute(X + "Name") == "InstallBar")
                {
                    continue;
                }
                foreach (var own in Owned.Where(a => box.Attribute(a) is not null))
                {
                    var name = (string?)box.Attribute(X + "Name") ?? (string?)box.Attribute("Title") ?? (string?)box.Attribute("Icon") ?? "";
                    offenders.Add($"{file}: {box.Name.LocalName} {name} sets {own}=\"{(string?)box.Attribute(own)}\"");
                }
            }
        }
        Assert.True(offenders.Count == 0,
            "these set what the shared card and bar styles own, so they sit out of line with the cards around them: "
            + string.Join("; ", offenders));
    }

    [Fact]
    public void Fr17_an_intro_note_keeps_the_space_before_the_cards_in_its_style()
    {
        var intro = AppXaml().Descendants(Wpf + "Style").Single(s => (string?)s.Attribute(X + "Key") == "PageIntro");
        Assert.Equal("{StaticResource Note}", (string?)intro.Attribute("BasedOn"));
        Assert.Equal("1,6,0,12", Setter(intro, "Margin"));
        var offenders = Views()
            .SelectMany(v => v.doc.Descendants(Wpf + "TextBlock")
                .Where(t => (string?)t.Attribute("Style") == "{StaticResource PageIntro}" && t.Attribute("Margin") is not null)
                .Select(t => $"{v.file}: {(string?)t.Attribute("Text")}"))
            .ToList();
        Assert.True(offenders.Count == 0, "these intro notes set their own margin: " + string.Join("; ", offenders));
    }
}

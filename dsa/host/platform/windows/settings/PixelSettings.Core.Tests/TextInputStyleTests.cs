using Xunit;
using System.Xml.Linq;

namespace Pixel.Settings.Core.Tests;

/// <summary>The library's text box draws a 1 px dark focus rectangle around itself, and its
/// selectable mode keeps that rectangle while dropping the padding, so a read-only value looked
/// like a cramped outlined box. Editable boxes take the library's look through App.xaml, and a
/// read-only value is plain selectable text.</summary>
public class TextInputStyleTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace Ui = "using:Pixel.Settings.Controls";

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string SettingsFolder()
    {
        // The tests run from dsa/target/settings/..., outside the source tree, so each folder
        // above is tried both as the settings folder and as the repository's dsa folder.
        string[] relative = { "PixelSettings", Path.Combine("host", "platform", "windows", "settings", "PixelSettings") };
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var found = relative.Select(r => Path.Combine(dir.FullName, r))
                .FirstOrDefault(p => File.Exists(Path.Combine(p, "App.xaml")));
            if (found is not null)
            {
                return Path.GetDirectoryName(found)!;
            }
        }
        throw new DirectoryNotFoundException("no settings folder above " + AppContext.BaseDirectory);
    }

    private static IEnumerable<(string File, XDocument Xaml)> AllXaml()
    {
        var root = SettingsFolder();
        return new[] { "PixelSettings", "PixelApkInstaller" }
            .SelectMany(app => Directory.EnumerateFiles(Path.Combine(root, app), "*.xaml", SearchOption.AllDirectories))
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj"))
            .Select(f => (Path.GetFileName(f), XDocument.Load(f)));
    }

    private static XDocument File_(string relative) =>
        XDocument.Load(Path.Combine(SettingsFolder(), "PixelSettings", relative));

    private static string? Setter(XElement style, string property) => style.Elements(Wpf + "Setter")
        .FirstOrDefault(s => (string?)s.Attribute("Property") == property)?.Attribute("Value")?.Value;

    private static XElement Style(string key) => File_("App.xaml").Descendants(Wpf + "Style")
        .Single(s => (string?)s.Attribute(X + "Key") == key);

    private static XElement Implicit(string type) => File_("App.xaml").Descendants(Wpf + "Style")
        .Single(s => (string?)s.Attribute("TargetType") == type && s.Attribute(X + "Key") is null);

    private static IEnumerable<XElement> TextBoxes(XDocument xaml) => xaml.Descendants(Wpf + "TextBox");

    [Fact]
    public void Fr17_a_text_box_keeps_the_library_look_without_its_focus_rectangle()
    {
        // WinUI's text box, based on its own style, in the app's font; no template of
        // the app's own replaces its focus indication.
        var style = Implicit("TextBox");
        Assert.Equal("{StaticResource DefaultTextBoxStyle}", (string?)style.Attribute("BasedOn"));
        Assert.Equal("{ThemeResource TextFont}", Setter(style, "FontFamily"));
        Assert.Equal("Center", Setter(style, "VerticalAlignment"));
        Assert.DoesNotContain(style.Elements(Wpf + "Setter"), s => (string?)s.Attribute("Property") == "Template");
    }

    [Fact]
    public void Fr17_a_read_only_value_is_never_the_library_text_box()
    {
        var offenders = AllXaml()
            .SelectMany(x => x.Xaml.Descendants(Wpf + "TextBox")
                .Where(e => e.Attribute("IsReadOnly") is not null)
                .Select(e => x.File + ": " + (string?)e.Attribute("Text")))
            .ToList();
        Assert.True(offenders.Count == 0,
            "These read-only values use a text box, which draws a frame around cramped text: "
            + string.Join("; ", offenders));
    }

    [Fact]
    public void Fr17_an_editable_box_does_not_override_the_library_metrics()
    {
        string[] overrides = { "MinHeight", "Height", "Padding", "BorderThickness", "BorderBrush", "Background", "Foreground", "FontFamily", "FontSize", "Style", "Template" };
        var offenders = AllXaml()
            .SelectMany(x => TextBoxes(x.Xaml)
                .Where(e => e.Parent?.Name != Wpf + "ControlTemplate" && e.Attribute("Style") is null)
                .SelectMany(e => overrides.Where(o => e.Attribute(o) is not null).Select(o => x.File + ": " + o)))
            .ToList();
        Assert.True(offenders.Count == 0, "These boxes override the look they take from the library: " + string.Join("; ", offenders));
    }

    [Fact]
    public void Fr17_every_plain_text_box_is_editable_and_selectable_text_is_a_text_block()
    {
        // A TextBox is for editing; a value to read is selectable text, a TextBlock
        // with selection on and no frame around it.
        var offenders = AllXaml()
            .SelectMany(x => x.Xaml.Descendants(Wpf + "TextBox")
                .Where(e => ((string?)e.Attribute("Style") ?? "").Contains("Selectable")
                    || e.Attribute("IsReadOnly") is not null)
                .Select(e => x.File + ": " + ((string?)e.Attribute(X + "Name") ?? (string?)e.Attribute("Text"))))
            .ToList();
        Assert.True(offenders.Count == 0,
            "Use a TextBox to edit and the selectable styles to read: " + string.Join("; ", offenders));
        Assert.Equal("TextBlock", (string?)Style("SelectableText").Attribute("TargetType"));
        Assert.Equal("TextBlock", (string?)Style("SelectableCode").Attribute("TargetType"));
    }

    [Fact]
    public void Fr17_selectable_text_has_no_frame_tab_stop_or_focus_mark()
    {
        var style = Style("SelectableText");
        Assert.Equal("TextBlock", (string?)style.Attribute("TargetType"));
        Assert.Equal("True", Setter(style, "IsTextSelectionEnabled"));
        Assert.Equal("{ThemeResource TextFont}", Setter(style, "FontFamily"));
        Assert.Equal("Wrap", Setter(style, "TextWrapping"));
        Assert.DoesNotContain(style.Elements(Wpf + "Setter"),
            s => (string?)s.Attribute("Property") is "Template" or "BorderThickness" or "Background");
        Assert.Equal("{StaticResource SelectableText}", (string?)Style("SelectableCode").Attribute("BasedOn"));
    }

    [Fact]
    public void Fr17_the_adb_command_has_its_own_filled_row_with_a_copy_button()
    {
        var block = Style("CodeBlock");
        Assert.Equal("{ThemeResource SubtleFillColorSecondaryBrush}", Setter(block, "Background"));
        Assert.Equal("4", Setter(block, "CornerRadius"));
        Assert.Equal("0,8,0,0", Setter(block, "Margin"));

        var page = File_(Path.Combine("Pages", "NetworkPage.xaml"));
        var command = page.Descendants(Wpf + "TextBlock").Single(e => (string?)e.Attribute(X + "Name") == "AdbCommand");
        var border = command.Ancestors(Wpf + "Border").First();
        Assert.Equal("{StaticResource CodeBlock}", (string?)border.Attribute("Style"));
        Assert.Contains(border.Descendants(Wpf + "Button"), b => (string?)b.Attribute("Click") == "OnCopyAdbCommand");
    }

    // The command line card once showed "pixel status | pixel settings | pixel memory" on one line,
    // which reads as a shell pipeline and could not be copied. Each command is its own filled
    // row with a copy button, as the adb command is, and the button copies only that command.
    [Fact]
    public void Fr17_the_command_line_card_offers_one_copy_button_per_command()
    {
        var page = File_(Path.Combine("Pages", "AdvancedPage.xaml"));
        var card = page.Descendants(Wpf + "TextBlock")
            .Single(t => (string?)t.Attribute("Text") == "{l:Text Key=CommandLineCard.Header}")
            .Ancestors(Ui + "CardControl").First();
        var texts = card.Descendants(Wpf + "TextBlock")
            .Where(t => (string?)t.Attribute("Style") == "{StaticResource SelectableCode}")
            .Select(t => (string?)t.Attribute("Text") ?? "").ToList();
        Assert.Equal(new[] { "pixel status", "pixel settings", "pixel memory" }, texts);
        Assert.DoesNotContain(texts, t => t.Contains(" | "));

        var buttons = card.Descendants(Wpf + "Button").ToList();
        Assert.Equal(texts.Count, buttons.Count);
        foreach (var box in card.Descendants(Wpf + "TextBlock")
            .Where(t => (string?)t.Attribute("Style") == "{StaticResource SelectableCode}"))
        {
            Assert.Equal("{StaticResource SelectableCode}", (string?)box.Attribute("Style"));
            var border = box.Ancestors(Wpf + "Border").First();
            Assert.Equal("{StaticResource CodeBlock}", (string?)border.Attribute("Style"));
            var button = border.Descendants(Wpf + "Button").Single();
            Assert.Equal((string?)box.Attribute("Text"), (string?)button.Attribute("Tag"));
            Assert.Equal("OnCopyCommand", (string?)button.Attribute("Click"));
            Assert.Equal("{StaticResource SubtleButtonStyle}", (string?)button.Attribute("Style"));
            Assert.Contains(button.Descendants(Wpf + "FontIcon"),
                i => (string?)i.Attribute("Glyph") == "\uE8C8");
            Assert.Equal("{l:Text Key=CopyButton.ToolTip}", (string?)button.Attribute("ToolTipService.ToolTip"));
            // The three buttons look alike, so each one's name says which command it copies.
            Assert.Equal("{Binding Tag, RelativeSource={RelativeSource Self}, Converter={StaticResource ItemName}, ConverterParameter=CopyButton.ToolTip}",
                (string?)button.Attribute(XName.Get("AutomationProperties.Name")));
        }

        var code = File.ReadAllText(Path.Combine(SettingsFolder(), "PixelSettings", "Pages", "AdvancedPage.xaml.cs"));
        var handler = code[code.IndexOf("void OnCopyCommand", StringComparison.Ordinal)..];
        Assert.Contains("button.Tag is not string command", handler);
        Assert.Contains("Shell.CopyText(command)", handler);
        Assert.Contains("Shell.ShowCopiedAsync(button)", handler);
    }

    [Fact]
    public void Fr17_the_adb_port_is_a_library_box_with_a_body_text_label()
    {
        var page = File_(Path.Combine("Pages", "NetworkPage.xaml"));
        var box = page.Descendants(Wpf + "TextBox").Single(e => (string?)e.Attribute(X + "Name") == "AdbPortBox");
        var label = box.Parent!.Elements(Wpf + "TextBlock").Single();
        // The label is a text in the card's content, so it takes CardValue like every other one.
        // CardValue is body text (the card title's size and weight, not a heading) and centres
        // itself on the box beside it.
        Assert.Equal("{StaticResource CardValue}", (string?)label.Attribute("Style"));
        var value = Style("CardValue");
        var title = Style("CardTitle");
        Assert.Equal(Setter(title, "FontSize"), Setter(value, "FontSize"));
        Assert.Equal(Setter(title, "FontWeight"), Setter(value, "FontWeight"));
        Assert.Equal("Center", (string?)label.Attribute("VerticalAlignment") ?? Setter(value, "VerticalAlignment"));
    }

    [Fact]
    public void Fr17_developer_mode_and_adb_are_on_the_network_page_only()
    {
        string[] adb = { "DeveloperModeSwitch", "AdbAutoConnectSwitch", "AdbCommand", "AdbPortBox" };
        var network = File_(Path.Combine("Pages", "NetworkPage.xaml"));
        var advanced = File_(Path.Combine("Pages", "AdvancedPage.xaml"));
        foreach (var name in adb)
        {
            Assert.Contains(network.Descendants(), e => (string?)e.Attribute(X + "Name") == name);
            Assert.DoesNotContain(advanced.Descendants(), e => (string?)e.Attribute(X + "Name") == name);
        }
    }

    [Fact]
    public void Fr17_the_drag_and_drop_note_wraps_inside_a_card()
    {
        var page = File_(Path.Combine("Pages", "AdvancedPage.xaml"));
        var note = page.Descendants(Wpf + "TextBlock").Single(e => (string?)e.Attribute("Text") == "{l:Text Key=FilesNote.Text}");
        Assert.Equal("{StaticResource CardDescription}", (string?)note.Attribute("Style"));
        Assert.Contains(note.Ancestors(), e => e.Name == Ui + "CardControl");
    }

    [Fact]
    public void Fr17_updates_holds_android_and_sits_above_advanced_and_logs_sits_directly_above_about_in_the_footer()
    {
        var window = File_("MainWindow.xaml");
        var menu = window.Descendants(Wpf + "NavigationView.MenuItems").Single().Elements()
            .Select(e => ((string?)e.Attribute("Content"))?.Replace("{l:Text Key=", "").Replace(".Content}", ""))
            .ToList();
        Assert.Equal(new[]
        {
            "NavGeneral", "NavMemory", "NavApps", "NavBackground", "NavWidgets", "NavGames", "NavDisplay",
            "NavIdentity", "NavNetwork", "NavUpdates", "NavAdvanced",
        }, menu);
        // Logs is not in the main list: it sits at the foot of the pane, directly above About.
        var footer = window.Descendants(Wpf + "NavigationView.FooterMenuItems").Single().Elements()
            .Select(e => (string?)e.Attribute("Content")).ToList();
        Assert.Equal(new[] { "{l:Text Key=NavLogs.Content}", "{l:Text Key=NavAbout.Content}" }, footer);
        var updates = File_(Path.Combine("Pages", "UpdatesPage.xaml"));
        foreach (var name in new[] { "Choice", "CheckNowButton", "ImageSwitch", "ProgramSwitch", "PrereleaseSwitch", "UpdateNowButton" })
        {
            Assert.Contains(updates.Descendants(), e => (string?)e.Attribute(X + "Name") == name);
        }
    }
}

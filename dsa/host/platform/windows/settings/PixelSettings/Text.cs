using System.Globalization;
using System.Resources;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml.Markup;

namespace Pixel.Settings;

/// <summary>The texts in the user's language, from Strings.resx (English) and
/// Strings.&lt;language&gt;.resx. The language is the one of Pixel's fourteen that the display
/// language resolves to (<see cref="UiLanguage"/>), so a pt-PT desktop reads the pt-BR table,
/// a zh-HK one the zh-TW table, and any language Pixel is not written in reads English. The
/// tables are the same .resx files as before, read through ResourceManager; WinUI's own
/// .resw mechanism is not used, so one set of translations serves both apps.</summary>
internal sealed class ResourceText : ITextSource
{
    private static readonly ResourceManager Manager =
        new("Pixel.Settings.Strings", typeof(ResourceText).Assembly);

    public string Get(string key)
    {
        try
        {
            return Manager.GetString(key, UiLanguage.Resolve(CultureInfo.CurrentUICulture).Culture) ?? key;
        }
        catch (MissingManifestResourceException)
        {
            return key;
        }
    }
}

/// <summary>The name the user sees. In Chinese this fork is 归若的Pixel For Windows; in every
/// other language the string table's own name stands, untranslated names included. The
/// tables themselves are not changed for this: the name is chosen here, in code, so the
/// translation work on Strings*.resx neither needs nor gets a fork name in other languages.
/// Internal names (the exe, the install folder, the service, data paths) are unchanged.</summary>
internal static class Brand
{
    public const string ForkName = "归若的Pixel For Windows";

    public static bool IsChinese =>
        UiLanguage.Resolve(CultureInfo.CurrentUICulture) is { } language
        && (language == UiLanguage.ChineseSimplified || language == UiLanguage.ChineseTraditional);

    /// <summary>The settings window's title and the sidebar's app name. In Chinese the
    /// fork's full name; in every other language the Pixel name, never the old product's
    /// (the string table's WindowTitle still carries it until the tables are renamed).</summary>
    public static string AppName(ITextSource text) => IsChinese ? ForkName : "Pixel Settings";

    /// <summary>The product name on the About page.</summary>
    public static string ProductName(ITextSource text) =>
        IsChinese ? ForkName : "Pixel for Windows";
}

/// <summary>A text in the user's language, in XAML: <c>{l:Text NavGeneral}</c>. With
/// <c>FirstLine=True</c> it is only the text's first line, as a setting shows its tool tip of
/// several lines under its name.</summary>
[MarkupExtensionReturnType(ReturnType = typeof(string))]
public sealed class TextExtension : MarkupExtension
{
    public TextExtension()
    {
    }

    public TextExtension(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = "";

    /// <summary>Whether only the text's first line is wanted.</summary>
    public bool FirstLine { get; set; }

    protected override object ProvideValue() =>
        FirstLine ? SettingText.FirstLine(App.Text.Get(Key)) : App.Text.Get(Key);
}

/// <summary>A list of choices from the Apps page's view model, in XAML:
/// <c>ItemsSource="{l:Choices StartSizeChoices}"</c>. A row's combo box takes its list from
/// the page, not the row, and a WinUI binding cannot reach an ancestor's data context; the
/// lists are read when the row is made, and the rows are made again when a list changes
/// (AppsViewModel.ChangedAll), so a row never shows a stale list.</summary>
[MarkupExtensionReturnType(ReturnType = typeof(object))]
public sealed class ChoicesExtension : MarkupExtension
{
    public ChoicesExtension()
    {
    }

    public ChoicesExtension(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = "";

    protected override object ProvideValue() => Key switch
    {
        "StartSizeChoices" => App.Apps.StartSizeChoices,
        "FullScreenChoices" => App.Apps.FullScreenChoices,
        "ImmersiveChoices" => App.Apps.ImmersiveChoices,
        "RootChoices" => App.Apps.RootChoices,
        _ => Array.Empty<object>(),
    };
}

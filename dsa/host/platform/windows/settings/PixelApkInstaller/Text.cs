using System.Globalization;
using System.Resources;
using Pixel.Settings.Core;

namespace Pixel.ApkInstaller;

/// <summary>The window's texts in the user's language, from the settings app's string tables
/// (Strings.resx and its translations), which this app embeds as its own. The language is the
/// one of Pixel's fourteen that the display language resolves to (<see cref="UiLanguage"/>), as
/// in the settings app, so both windows speak the same language.</summary>
internal sealed class ResourceText : ITextSource
{
    private static readonly ResourceManager Manager =
        new("Pixel.ApkInstaller.Strings", typeof(ResourceText).Assembly);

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

/// <summary>The window's title. In Chinese this fork is 归若的Pixel For Windows, and the
/// installer says so; in every other language the string table's own name stands. Chosen in
/// code, as in the settings app, so the tables are not changed for the fork name.</summary>
internal static class Brand
{
    public static string WindowTitle(ITextSource text)
    {
        var language = UiLanguage.Resolve(CultureInfo.CurrentUICulture);
        var chinese = language == UiLanguage.ChineseSimplified
            || language == UiLanguage.ChineseTraditional;
        return chinese
            ? $"归若的Pixel For Windows · {text.Get("ApkWindow_Caption")}"
            : text.Get("ApkWindow_Caption");
    }
}

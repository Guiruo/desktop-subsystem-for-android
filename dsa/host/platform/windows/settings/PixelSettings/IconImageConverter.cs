using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Pixel.Settings.Core;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Pixel.Settings;

/// <summary>Turns an app's PNG icon into an image decoded at the size it is shown
/// (<see cref="IconDecodeSize"/>), the shown size in device independent pixels given as the
/// converter parameter. Without it each icon is decoded at its own size, 256 px for most, and
/// again every time a list is rebuilt; here each icon is decoded once for each size.</summary>
public sealed class IconImageConverter : IValueConverter
{
    private static readonly ConditionalWeakTable<byte[], Dictionary<int, ImageSource>> Decoded = new();

    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is not byte[] { Length: > 0 } png)
        {
            return null;
        }
        var shown = double.TryParse(parameter as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var dip)
            ? dip
            : 32;
        try
        {
            var pixels = IconDecodeSize.Pixels(shown, Scale(), SourceWidth(png));
            var sizes = Decoded.GetOrCreateValue(png);
            if (sizes.TryGetValue(pixels, out var image))
            {
                return image;
            }
            var bitmap = new BitmapImage { DecodePixelWidth = pixels };
            using var stream = new MemoryStream(png);
            bitmap.SetSource(stream.AsRandomAccessStream());
            sizes[pixels] = bitmap;
            return bitmap;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException
                                      or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            // An icon Windows cannot decode shows as no icon, as before.
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();

    /// <summary>The icon's own width, read from the PNG header without decoding it.</summary>
    private static int SourceWidth(byte[] png)
    {
        // PNG: 8-byte signature, then the IHDR chunk whose width is a big-endian
        // 32-bit integer at byte 16.
        if (png.Length < 24 || png[0] != 0x89 || png[1] != (byte)'P')
        {
            return 0;
        }
        return png[16] << 24 | png[17] << 16 | png[18] << 8 | png[19];
    }

    /// <summary>The main window's scale on its monitor; 1 before it is shown.</summary>
    private static double Scale() =>
        App.MainWindow?.Content?.XamlRoot?.RasterizationScale ?? 1.0;
}

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace Cervantes.App.Support.Converters;

/// <summary>
/// Stored image bytes as something an Image control can show. A ConverterParameter is the pixel width to decode
/// to, so a list of thumbnails does not hold every picture at full size.
/// </summary>
public sealed class BytesToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] { Length: > 0 } content)
            return null;

        using var stream = new MemoryStream(content);
        return parameter is string width && int.TryParse(width, out var pixels)
            ? Bitmap.DecodeToWidth(stream, pixels)
            : new Bitmap(stream);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

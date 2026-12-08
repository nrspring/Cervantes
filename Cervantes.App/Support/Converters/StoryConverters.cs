using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Styling;

namespace Cervantes.App.Support.Converters;

/// <summary>
/// A story status code as its colour, read from the Status{code}Brush resources in CervantesStyles, so the palette
/// stays in one place.
/// </summary>
public sealed class StatusBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Resource($"Status{value}Brush") ?? Resource("MutedTextBrush");

    private static object? Resource(string key) =>
        Application.Current?.TryGetResource(key, ThemeVariant.Dark, out var found) == true ? found : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>The first letter of a title, for a cover that has no picture.</summary>
public sealed class InitialConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value as string ?? string.Empty;
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
                return char.ToUpper(c, culture).ToString();
        }

        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Text with its line breaks closed up, so that a single trimmed line shows as much of it as fits.</summary>
public sealed class OneLineConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text ? string.Join(' ', text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>True when both values are the same object: used to mark the story that is open.</summary>
public sealed class SameObjectConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Count == 2 && values[0] is not null && ReferenceEquals(values[0], values[1]);
}

/// <summary>True when the first value is one of the things in the second: used to mark the chapters off the path.</summary>
public sealed class ContainedInConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Count == 2 && values[1] is IEnumerable<object> among && among.Contains(values[0]);
}

/// <summary>A page name as its menu icon, read from the Icon{name} geometry resources. Unknown pages get a book.</summary>
public sealed class SectionIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var app = Application.Current;
        if (app is null)
            return null;

        return app.TryGetResource($"Icon{value}", ThemeVariant.Dark, out var icon) ? icon
            : app.TryGetResource("IconStories", ThemeVariant.Dark, out var book) ? book
            : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

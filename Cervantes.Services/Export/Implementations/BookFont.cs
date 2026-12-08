using System.Text;
using SkiaSharp;

namespace Cervantes.Services.Export.Implementations;

/// <summary>
/// A typeface at one size. What it has no letter for is drawn in a font of the computer's that has.
/// </summary>
internal sealed class BookFont
{
    private readonly SKFont _font;
    private readonly Dictionary<int, SKFont?> _others = [];

    public BookFont(string family, float size, SKFontStyle? style = null)
    {
        Size = size;
        _font = Make(SKTypeface.FromFamilyName(family, style ?? SKFontStyle.Normal) ?? SKTypeface.Default, size);
    }

    public float Size { get; }

    /// <summary>How tall a capital stands.</summary>
    public float CapHeight => _font.Metrics.CapHeight > 0 ? _font.Metrics.CapHeight : Size * 0.68f;

    public float Width(string text) => Runs(text).Sum(x => x.Font.MeasureText(x.Text));

    /// <summary>With its left end and baseline at the point given.</summary>
    public void Draw(SKCanvas canvas, string text, float x, float y, SKPaint ink)
    {
        foreach (var (run, font) in Runs(text))
        {
            canvas.DrawText(run, x, y, SKTextAlign.Left, font, ink);
            x += font.MeasureText(run);
        }
    }

    private IEnumerable<(string Text, SKFont Font)> Runs(string text)
    {
        if (text.Length == 0 || _font.ContainsGlyphs(text))
            return [(text, _font)];

        var runs = new List<(string, SKFont)>();
        var run = new StringBuilder();
        var current = _font;
        foreach (var rune in text.EnumerateRunes())
        {
            var font = _font.ContainsGlyph(rune.Value) ? _font : Other(rune.Value) ?? _font;
            if (font != current && run.Length > 0)
            {
                runs.Add((run.ToString(), current));
                run.Clear();
            }

            current = font;
            run.Append(rune.ToString());
        }

        runs.Add((run.ToString(), current));
        return runs;
    }

    private SKFont? Other(int character)
    {
        if (!_others.TryGetValue(character, out var font))
        {
            var face = SKFontManager.Default.MatchCharacter(character);
            _others[character] = font = face is null ? null : Make(face, Size);
        }

        return font;
    }

    // Unhinted and placed to a fraction of a point, so that a line measures the same on screen as in the PDF.
    private static SKFont Make(SKTypeface face, float size) => new(face, size)
    {
        Subpixel = true,
        LinearMetrics = true,
        Hinting = SKFontHinting.None,
        Edging = SKFontEdging.Antialias
    };
}

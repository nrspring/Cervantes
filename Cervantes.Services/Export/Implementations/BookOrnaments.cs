using SkiaSharp;
using Cervantes.Services.Export.Models;

namespace Cervantes.Services.Export.Implementations;

/// <summary>The decorations, drawn as lines and shapes so that no font has to have them.</summary>
internal static class BookOrnaments
{
    /// <summary>An ornament centred on the point given, about <paramref name="width"/> across.</summary>
    public static void Draw(SKCanvas canvas, string style, float x, float y, float width, SKColor ink)
    {
        using var line = Stroke(ink, 0.8f);
        using var fill = new SKPaint { Color = ink, IsAntialias = true };
        var half = width / 2;

        switch (style)
        {
            case BookOrnamentStyles.RULE:
                canvas.DrawLine(x - half, y, x - 9, y, line);
                canvas.DrawLine(x + 9, y, x + half, y, line);
                Diamond(canvas, x, y, 4, fill);
                break;

            case BookOrnamentStyles.FLOURISH:
                // One side drawn, then mirrored: a long swelling stroke that ends in a curl, with a leaf above it.
                var s = half / 60;
                foreach (var side in new[] { s, -s })
                {
                    using var stroke = new SKPath();
                    stroke.MoveTo(x + side * 5, y);
                    stroke.CubicTo(x + side * 18, y - 9, x + side * 30, y + 8, x + side * 46, y + 1);
                    stroke.CubicTo(x + side * 54, y - 3, x + side * 60, y - 6, x + side * 55, y - 8);
                    stroke.CubicTo(x + side * 51, y - 9, x + side * 50, y - 4, x + side * 54, y - 4);
                    canvas.DrawPath(stroke, line);

                    using var leaf = new SKPath();
                    leaf.MoveTo(x + side * 16, y - 2);
                    leaf.QuadTo(x + side * 20, y - 10, x + side * 29, y - 8);
                    leaf.QuadTo(x + side * 25, y - 1, x + side * 16, y - 2);
                    leaf.Close();
                    canvas.DrawPath(leaf, fill);
                }

                Diamond(canvas, x, y, 3.2f, fill);
                break;

            case BookOrnamentStyles.STARS:
                Star(canvas, x - 18, y, 4, line);
                Star(canvas, x, y, 5, line);
                Star(canvas, x + 18, y, 4, line);
                break;
        }
    }

    /// <summary>A border round the page.</summary>
    public static void Frame(SKCanvas canvas, string style, SKRect box, SKColor ink)
    {
        if (style is not (BookBorders.FINE or BookBorders.CORNERED))
            return;

        using var line = Stroke(ink, 0.7f);
        if (style == BookBorders.FINE)
        {
            canvas.DrawRect(box, line);
            return;
        }

        // Two rules, one heavy and one light, with the corners marked.
        using var heavy = Stroke(ink, 1.6f);
        canvas.DrawRect(box, heavy);
        var inner = box;
        inner.Inflate(-4, -4);
        canvas.DrawRect(inner, line);

        using var fill = new SKPaint { Color = ink, IsAntialias = true };
        using var paper = new SKPaint { Color = SKColors.White };
        foreach (var (x, y) in new[] { (box.Left, box.Top), (box.Right, box.Top), (box.Left, box.Bottom), (box.Right, box.Bottom) })
        {
            canvas.DrawRect(SKRect.Create(x - 7, y - 7, 14, 14), paper);
            canvas.DrawRect(SKRect.Create(x - 6, y - 6, 12, 12), line);
            Diamond(canvas, x, y, 3.5f, fill);
        }
    }

    private static SKPaint Stroke(SKColor ink, float width) => new()
    {
        Color = ink,
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = width,
        StrokeCap = SKStrokeCap.Round
    };

    private static void Diamond(SKCanvas canvas, float x, float y, float size, SKPaint fill)
    {
        using var path = new SKPath();
        path.MoveTo(x, y - size);
        path.LineTo(x + size, y);
        path.LineTo(x, y + size);
        path.LineTo(x - size, y);
        path.Close();
        canvas.DrawPath(path, fill);
    }

    private static void Star(SKCanvas canvas, float x, float y, float size, SKPaint line)
    {
        for (var i = 0; i < 3; i++)
        {
            var angle = MathF.PI / 3 * i + MathF.PI / 2;
            var (dx, dy) = (MathF.Cos(angle) * size, MathF.Sin(angle) * size);
            canvas.DrawLine(x - dx, y - dy, x + dx, y + dy, line);
        }
    }
}

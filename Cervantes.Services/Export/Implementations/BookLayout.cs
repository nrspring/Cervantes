using System.Globalization;
using SkiaSharp;
using Cervantes.Services.Export.Models;

namespace Cervantes.Services.Export.Implementations;

/// <summary>One page of a book. What is on it is placed from the top left corner of the space inside the margins.</summary>
internal sealed class BookPage
{
    public List<Action<SKCanvas>> Marks { get; } = [];

    /// <summary>The number printed on it; none on the pages before the first chapter, or on a page left empty.</summary>
    public int? Number { get; set; }

    /// <summary>A chapter begins here.</summary>
    public bool IsOpening { get; set; }

    public bool IsBlank => Marks.Count == 0;
}

/// <summary>The space round the writing, in points. Inner is the side that is bound.</summary>
internal readonly record struct BookMargins(float Top, float Bottom, float Inner, float Outer);

/// <summary>A book laid out in pages, which can be shown one at a time or saved as a PDF.</summary>
public sealed class BookLayout
{
    internal static readonly SKColor Ink = new(0x1B, 0x19, 0x16);

    private readonly IReadOnlyList<BookPage> _pages;
    private readonly BookOptions _options;
    private readonly BookMargins _margins;
    private readonly BookFont _folio;
    private readonly string _title;

    internal BookLayout(IReadOnlyList<BookPage> pages, BookOptions options, BookMargins margins, BookFont folio,
        string title, IReadOnlyList<int> chapterPages)
    {
        _pages = pages;
        _options = options;
        _margins = margins;
        _folio = folio;
        _title = title;
        ChapterPages = chapterPages;
        var size = BookPageSizes.For(options.PageSize);
        Width = size.Width;
        Height = size.Height;
    }

    public int PageCount => _pages.Count;

    /// <summary>The size of a page, in points.</summary>
    public float Width { get; }
    public float Height { get; }

    /// <summary>Which page each chapter starts on, counting every page from nought.</summary>
    public IReadOnlyList<int> ChapterPages { get; }

    /// <summary>A page as a PNG image of the given width, to look at.</summary>
    public byte[] RenderPage(int index, int pixelWidth)
    {
        var scale = pixelWidth / Width;
        using var bitmap = new SKBitmap(pixelWidth, (int)Math.Round(Height * scale));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            canvas.Scale(scale);
            Draw(canvas, index);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    /// <summary>The whole book as the bytes of a PDF file.</summary>
    public byte[] ToPdf()
    {
        using var buffer = new MemoryStream();
        using (var document = SKDocument.CreatePdf(buffer, new SKDocumentPdfMetadata
               {
                   Title = _title,
                   Author = _options.Author ?? string.Empty,
                   Creator = "Cervantes",
                   Creation = DateTime.Now,
                   Modified = DateTime.Now,
                   RasterDpi = 300,
                   EncodingQuality = 92
               }))
        {
            for (var i = 0; i < _pages.Count; i++)
            {
                Draw(document.BeginPage(Width, Height), i);
                document.EndPage();
            }

            document.Close();
        }

        return buffer.ToArray();
    }

    private void Draw(SKCanvas canvas, int index)
    {
        var page = _pages[index];
        if (page.IsBlank)
            return;

        // The first page is a right-hand one, and they take turns from there.
        var right = index % 2 == 0;
        var left = !_options.DoubleSided
            ? (_margins.Inner + _margins.Outer) / 2
            : right ? _margins.Inner : _margins.Outer;

        var inset = Math.Min(_margins.Outer, _margins.Top) * 0.4f;
        BookOrnaments.Frame(canvas, _options.Border, new SKRect(inset, inset, Width - inset, Height - inset), Ink);

        canvas.Save();
        canvas.Translate(left, _margins.Top);
        foreach (var mark in page.Marks)
            mark(canvas);
        canvas.Restore();

        if (page.Number is { } number && _options.PageNumbers != BookPageNumbers.NONE)
            DrawNumber(canvas, page, number, left, right);
    }

    private void DrawNumber(SKCanvas canvas, BookPage page, int number, float left, bool right)
    {
        var text = number.ToString(CultureInfo.CurrentCulture);
        var textWidth = Width - _margins.Inner - _margins.Outer;
        var width = _folio.Width(text);

        // Where a chapter begins there is nothing at the head of the page, so a number up there goes to the foot.
        var place = _options.PageNumbers == BookPageNumbers.TOP_OUTER && page.IsOpening
            ? BookPageNumbers.BOTTOM_CENTER
            : _options.PageNumbers;

        // Printed on one side only, the outer edge is always the right.
        var outer = !_options.DoubleSided || right ? left + textWidth - width : left;
        var x = place == BookPageNumbers.BOTTOM_CENTER ? left + (textWidth - width) / 2 : outer;
        var y = place == BookPageNumbers.TOP_OUTER
            ? _margins.Top * 0.68f
            : Height - _margins.Bottom * 0.52f + _folio.CapHeight / 2;

        using var ink = new SKPaint { Color = Ink, IsAntialias = true };
        _folio.Draw(canvas, text, x, y, ink);
    }
}

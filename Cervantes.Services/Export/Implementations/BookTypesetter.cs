using System.Globalization;
using SkiaSharp;
using Cervantes.Services.Export.Models;

namespace Cervantes.Services.Export.Implementations;

/// <summary>
/// Lays a book out: a title page, a contents page, each chapter from the top of a fresh page, and the appendix.
/// Used once, for one layout.
/// </summary>
internal sealed class BookTypesetter
{
    private const int DROPPED_LINES = 3;

    private readonly BookContent _content;
    private readonly BookOptions _options;
    private readonly BookMargins _margins;
    private readonly SKPaint _ink = new() { Color = BookLayout.Ink, IsAntialias = true };

    private readonly string _family;
    private readonly BookFont _body;
    private readonly BookFont _italic;
    private readonly BookFont _small;
    private readonly BookFont _title;
    private readonly BookFont _display;
    private readonly BookFont _name;

    private readonly float _width;
    private readonly float _height;
    private readonly float _line;
    private readonly float _indent;

    // The pages being filled, and how far down the last of them.
    private List<BookPage> _pages = [];
    private float _y;

    public BookTypesetter(BookContent content, BookOptions options, IReadOnlyList<string> typefaces)
    {
        _content = content;
        _options = options;

        var size = BookPageSizes.For(options.PageSize);

        // Sheets for an office printer take wider margins than the sizes books are made in.
        _margins = size.Width > 500
            ? new BookMargins(72, 76, 92, 78)
            : new BookMargins(size.Height * 0.085f, size.Height * 0.095f, size.Width * 0.135f, size.Width * 0.105f);
        _width = size.Width - _margins.Inner - _margins.Outer;
        _height = size.Height - _margins.Top - _margins.Bottom;

        _family = typefaces.Contains(options.Typeface) ? options.Typeface : typefaces[0];
        var points = Math.Clamp(options.TypeSize, 8, 16);
        _body = new BookFont(_family, points);
        _italic = new BookFont(_family, points, SKFontStyle.Italic);
        _small = new BookFont(_family, points * 0.82f);
        _name = new BookFont(_family, points * 1.25f, SKFontStyle.Bold);
        _title = new BookFont(_family, points * 1.9f);
        _display = new BookFont(_family, points * 2.8f);
        _line = points * 1.38f;
        _indent = points * 1.6f;
    }

    public BookLayout Set()
    {
        // The chapters come first, as the contents page needs to know where each begins.
        var body = new List<BookPage>();
        _pages = body;
        var starts = new List<int>();
        for (var i = 0; i < _content.Chapters.Count; i++)
        {
            starts.Add(OpenPage());
            Chapter(_content.Chapters[i], i + 1);
        }

        var appendix = new List<(string Title, int Page)>();
        if (_options.AppendixCharacters && _content.Characters.Count > 0)
            appendix.Add(("Characters", Appendix("Characters", _content.Characters)));
        if (_options.AppendixScenes && _content.Scenes.Count > 0)
            appendix.Add(("Scenes", Appendix("Scenes", _content.Scenes)));
        if (_options.AppendixNotes && _content.NoteEntries.Count > 0)
            appendix.Add(("Notes", Appendix("Notes", _content.NoteEntries)));

        for (var i = 0; i < body.Count; i++)
        {
            if (!body[i].IsBlank)
                body[i].Number = i + 1;
        }

        var front = new List<BookPage>();
        _pages = front;
        if (_options.TitlePage)
        {
            NewPage();
            TitlePage();
        }

        if (_options.Contents && _content.Chapters.Count > 0)
        {
            ToRightHand();
            NewPage();
            ContentsPage(starts, appendix);
        }

        // So that the first chapter is on a right-hand page.
        ToRightHand();

        return new BookLayout([.. front, .. body], _options, _margins, _small, _content.Title,
            starts.Select(x => front.Count + x).ToList());
    }

    // ───────────── Pages ─────────────

    private void NewPage()
    {
        _pages.Add(new BookPage());
        _y = 0;
    }

    private void ToRightHand()
    {
        if (_options.DoubleSided && _pages.Count % 2 != 0)
            _pages.Add(new BookPage());
    }

    /// <summary>A fresh page for a chapter or a part of the appendix to begin on. Returns its place.</summary>
    private int OpenPage()
    {
        ToRightHand();
        NewPage();
        _pages[^1].IsOpening = true;
        return _pages.Count - 1;
    }

    private void Mark(Action<SKCanvas> mark) => _pages[^1].Marks.Add(mark);

    private bool Fits(float height) => _y + height <= _height + 0.5f;

    // ───────────── Chapters ─────────────

    private void Chapter(BookChapter chapter, int number)
    {
        Heading(chapter.Title, _options.ChapterNumbers ? $"CHAPTER {number}" : null);

        var first = true;
        var opening = true;
        foreach (var (paragraph, after) in Paragraphs(chapter.Text))
        {
            if (IsBreak(paragraph))
            {
                SectionBreak();
                first = true;
                opening = false;
                continue;
            }

            if (after && !first)
            {
                // A gap the writer left: a line of space, and the next paragraph starts at the margin.
                _y += _line;
                first = true;
            }

            if (!(opening && _options.DropCapitals && Dropped(paragraph)))
                Paragraph(paragraph, _body, first ? 0 : _indent);

            first = false;
            opening = false;
        }
    }

    private void Heading(string title, string? over)
    {
        _y = _height * 0.1f;

        if (over is not null)
        {
            var at = _y + _small.Size;
            Mark(canvas => Spaced(canvas, over, _small, (_width - SpacedWidth(over, _small, 2.2f)) / 2, at, 2.2f));
            _y += _small.Size * 2.6f;
        }

        Centred(title, _title, _title.Size * 1.22f);

        if (_options.Ornament != BookOrnamentStyles.NONE)
        {
            var at = _y + _line * 1.3f;
            Mark(canvas => BookOrnaments.Draw(canvas, _options.Ornament, _width / 2, at, Math.Min(130, _width * 0.45f), BookLayout.Ink));
            _y += _line * 2;
        }

        _y += _line * 2;
    }

    // Each line that has writing on it is a paragraph. Blank lines are how many writers part their paragraphs, so a
    // gap counts as one the writer means only if it is bigger than the usual one in that text.
    private static List<(string Text, bool AfterGap)> Paragraphs(string text)
    {
        var found = new List<(string Text, int Blank)>();
        var blank = 0;
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                blank++;
            }
            else
            {
                found.Add((line.Trim(), blank));
                blank = 0;
            }
        }

        var usual = found.Skip(1).GroupBy(x => x.Blank).OrderByDescending(x => x.Count()).ThenBy(x => x.Key)
            .Select(x => x.Key).FirstOrDefault();

        return found.Select((x, i) => (x.Text, i > 0 && x.Blank > usual)).ToList();
    }

    // A line of nothing but asterisks or the like, which writers put between the parts of a chapter.
    private static bool IsBreak(string paragraph) =>
        paragraph.All(x => x is '*' or '#' or '~' or '-' or '—' or '–' or '·' or '•' or '⁂' or ' ');

    private void SectionBreak()
    {
        var height = _line * 2.4f;
        if (!Fits(height + _line * 2))
            NewPage();

        var at = _y + height / 2;
        var style = _options.Ornament;
        Mark(canvas =>
        {
            if (style == BookOrnamentStyles.NONE)
                _body.Draw(canvas, "*   *   *", (_width - _body.Width("*   *   *")) / 2, at + _body.Size / 3, _ink);
            else
                BookOrnaments.Draw(canvas, style, _width / 2, at, Math.Min(80, _width * 0.3f), BookLayout.Ink);
        });
        _y += height;
    }

    /// <summary>A chapter's first paragraph with a large first letter. False if it does not begin with a letter.</summary>
    private bool Dropped(string paragraph)
    {
        var letter = 0;
        while (letter < paragraph.Length && char.IsPunctuation(paragraph[letter]))
            letter++;
        if (letter >= paragraph.Length || !char.IsLetter(paragraph[letter]))
            return false;

        var before = paragraph[..letter];
        var capital = paragraph.Substring(letter, 1);
        var rest = paragraph[(letter + 1)..];

        // Tall enough to stand from the top of the first line's capitals to the foot of the third line's.
        var tall = _line * (DROPPED_LINES - 1) + _body.CapHeight;
        var large = new BookFont(_family, 100 * tall / new BookFont(_family, 100).CapHeight);
        var quote = new BookFont(_family, _body.Size * 1.7f);

        var quoteWidth = before.Length > 0 ? quote.Width(before) : 0;
        var taken = quoteWidth + large.Width(capital) + _body.Size * 0.35f;
        var lines = BookLines.Break(rest, _body, i => i < DROPPED_LINES ? _width - taken : _width, DROPPED_LINES);

        if (!Fits((DROPPED_LINES + 1) * _line))
            NewPage();

        var top = _y;
        var baseline = top + _body.Size + _line * (DROPPED_LINES - 1);
        Mark(canvas =>
        {
            if (before.Length > 0)
                quote.Draw(canvas, before, 0, top + _body.Size - _body.CapHeight + quote.CapHeight, _ink);
            large.Draw(canvas, capital, quoteWidth, baseline, _ink);
        });

        foreach (var line in lines.Take(DROPPED_LINES))
            Line(line, _body, taken, _width - taken);

        // A paragraph of a line or two still leaves room for the whole letter.
        _y = top + DROPPED_LINES * _line;
        Place(lines.Skip(DROPPED_LINES).ToList(), _body, 0);
        return true;
    }

    // ───────────── Paragraphs ─────────────

    private void Paragraph(string text, BookFont font, float indent)
    {
        var lines = BookLines.Break(text, font, i => i == 0 ? _width - indent : _width, indent > 0 ? 1 : 0);
        Place(lines, font, indent);
    }

    // Never leaving one line of a paragraph at the foot of a page, nor carrying one over to the next.
    private void Place(IReadOnlyList<BookLine> lines, BookFont font, float indent)
    {
        for (var next = 0; next < lines.Count;)
        {
            var room = (int)((_height - _y + 0.5f) / _line);
            var left = lines.Count - next;
            var take = Math.Min(room, left);
            if (take < left)
            {
                if (left - take == 1)
                    take--;
                if (take == 1 && next == 0)
                    take = 0;
            }

            if (take <= 0)
            {
                if (_y > 0)
                {
                    NewPage();
                    continue;
                }

                take = Math.Max(1, Math.Min(room, left));
            }

            for (var i = 0; i < take; i++, next++)
                Line(lines[next], font, next == 0 ? indent : 0, next == 0 ? _width - indent : _width);

            if (next < lines.Count)
                NewPage();
        }
    }

    // One justified line, a word at a time.
    private void Line(BookLine line, BookFont font, float from, float width)
    {
        var baseline = _y + font.Size;
        var space = font.Width(" ");
        var words = line.Words;
        var gaps = words.SkipLast(1).Count(x => x.SpaceAfter);
        var length = words.Sum(x => x.Width) + gaps * space;

        var gap = space;
        if (gaps > 0 && (!line.IsLast || length > width))
        {
            // A line that would gape is left short instead.
            var spread = space + (width - length) / gaps;
            if (spread <= space * 3.5f)
                gap = spread;
        }

        Mark(canvas =>
        {
            var x = from;
            for (var i = 0; i < words.Count; i++)
            {
                var spaced = words[i].SpaceAfter && i < words.Count - 1;

                // The space is written too, so that text copied from the PDF keeps its words apart.
                font.Draw(canvas, spaced ? words[i].Text + " " : words[i].Text, x, baseline, _ink);
                x += words[i].Width + (spaced ? gap : 0);
            }
        });
        _y += _line;
    }

    private void Centred(string text, BookFont font, float height)
    {
        foreach (var line in BookLines.Break(text, font, _ => _width * 0.9f))
        {
            var words = line.Text;
            var at = _y + font.Size;
            Mark(canvas => font.Draw(canvas, words, (_width - font.Width(words)) / 2, at, _ink));
            _y += height;
        }
    }

    private void Left(string text, BookFont font, float height)
    {
        foreach (var line in BookLines.Break(text, font, _ => _width))
        {
            if (!Fits(height))
                NewPage();

            var words = line.Text;
            var at = _y + font.Size;
            Mark(canvas => font.Draw(canvas, words, 0, at, _ink));
            _y += height;
        }
    }

    // Letters set apart.
    private void Spaced(SKCanvas canvas, string text, BookFont font, float x, float baseline, float apart)
    {
        foreach (var letter in text)
        {
            font.Draw(canvas, letter.ToString(), x, baseline, _ink);
            x += font.Width(letter.ToString()) + apart;
        }
    }

    private static float SpacedWidth(string text, BookFont font, float apart) =>
        text.Sum(x => font.Width(x.ToString())) + apart * (text.Length - 1);

    // ───────────── Before and after the chapters ─────────────

    private void TitlePage()
    {
        var cover = _options.CoverPicture && _content.Cover is { Length: > 0 } bytes ? SKImage.FromEncodedData(bytes) : null;

        _y = _height * (cover is null ? 0.24f : 0.02f);
        if (cover is not null)
        {
            var scale = Math.Min(_width * 0.8f / cover.Width, _height * 0.48f / cover.Height);
            var box = SKRect.Create((_width - cover.Width * scale) / 2, _y, cover.Width * scale, cover.Height * scale);
            Mark(canvas => canvas.DrawImage(cover, box, new SKSamplingOptions(SKCubicResampler.Mitchell)));
            _y = box.Bottom + _line * 2;
        }

        Centred(_content.Title, _display, _display.Size * 1.18f);

        if (_options.Ornament != BookOrnamentStyles.NONE)
        {
            var at = _y + _line * 1.4f;
            Mark(canvas => BookOrnaments.Draw(canvas, _options.Ornament, _width / 2, at, Math.Min(150, _width * 0.55f), BookLayout.Ink));
        }

        if (!string.IsNullOrWhiteSpace(_options.Author))
        {
            _y = Math.Max(_y + _line * 3.5f, _height * 0.8f);
            Centred(_options.Author.Trim(), _title, _title.Size * 1.2f);
        }
    }

    private void ContentsPage(IReadOnlyList<int> starts, IReadOnlyList<(string Title, int Page)> appendix)
    {
        Heading("Contents", null);

        for (var i = 0; i < _content.Chapters.Count; i++)
            Entry(_options.ChapterNumbers ? $"{i + 1}." : null, _content.Chapters[i].Title, starts[i] + 1);

        if (appendix.Count > 0)
            _y += _line;
        foreach (var (title, page) in appendix)
            Entry(null, title, page + 1);
    }

    private void Entry(string? number, string title, int page)
    {
        var inset = _options.ChapterNumbers ? _body.Width("000. ") : 0;

        // Without numbers on the pages there is nothing to send the reader to.
        var folio = _options.PageNumbers == BookPageNumbers.NONE ? null : page.ToString(CultureInfo.CurrentCulture);
        var room = _width - inset - _body.Width("0000   ");
        var lines = BookLines.Break(title, _body, _ => room);

        if (!Fits(lines.Count * _line))
            NewPage();

        for (var i = 0; i < lines.Count; i++)
        {
            var words = lines[i].Text;
            var baseline = _y + _body.Size;
            var first = i == 0;
            var last = i == lines.Count - 1;
            Mark(canvas =>
            {
                if (first && number is not null)
                    _body.Draw(canvas, number, 0, baseline, _ink);
                _body.Draw(canvas, words, inset, baseline, _ink);

                if (!last || folio is null)
                    return;

                var end = _width - _body.Width(folio);
                var dot = _body.Width(" .");
                for (var x = end - dot * 2; x > inset + _body.Width(words) + dot / 2; x -= dot)
                    _body.Draw(canvas, " .", x, baseline, _ink);
                _body.Draw(canvas, folio, end, baseline, _ink);
            });
            _y += _line;
        }

        _y += _line * 0.2f;
    }

    private int Appendix(string title, IReadOnlyList<BookEntry> entries)
    {
        var start = OpenPage();
        Heading(title, "APPENDIX");

        foreach (var entry in entries)
        {
            // A name is not left at the foot of a page with nothing under it.
            if (!Fits(_line * 6))
                NewPage();

            Left(entry.Name, _name, _name.Size * 1.35f);
            Left(entry.Where, _italic, _line);
            _y += _line * 0.4f;
            foreach (var field in entry.Fields)
                Field(field);
            _y += _line * 1.2f;
        }

        return start;
    }

    private void Field(BookField field)
    {
        if (field.Label is { } label)
        {
            if (!Fits(_line * 3))
                NewPage();

            var at = _y + _small.Size * 1.1f;
            var text = label.ToUpper(CultureInfo.CurrentCulture);
            Mark(canvas => Spaced(canvas, text, _small, 0, at, 1.2f));
            _y += _line * 1.05f;
        }

        foreach (var (paragraph, _) in Paragraphs(field.Text))
            Paragraph(paragraph, _body, 0);
        _y += _line * 0.35f;
    }
}

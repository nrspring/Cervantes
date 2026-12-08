using System.Text;

namespace Cervantes.Services.Export.Implementations;

/// <summary>A word, or the part of a hyphenated one that a line can end after.</summary>
internal readonly record struct BookWord(string Text, float Width, bool SpaceAfter);

internal sealed record BookLine(IReadOnlyList<BookWord> Words, bool IsLast)
{
    /// <summary>The line as it reads.</summary>
    public string Text => string.Concat(Words.Select((x, i) => x.SpaceAfter && i < Words.Count - 1 ? x.Text + " " : x.Text));
}

/// <summary>Breaks a paragraph into lines.</summary>
internal static class BookLines
{
    // How far the spaces of a justified line may be squeezed.
    private const float TIGHTEST = 0.8f;

    /// <summary>
    /// The breaks are chosen for the paragraph as a whole, to keep the spacing of justified lines as even as it can
    /// be: filling each line in turn leaves some of them gaping.
    /// </summary>
    /// <param name="measure">The width of each line, by its number from nought.</param>
    /// <param name="narrowed">How many lines at the start are not of full width.</param>
    public static List<BookLine> Break(string text, BookFont font, Func<int, float> measure, int narrowed = 0)
    {
        var words = Words(text, font, measure(0));
        var space = font.Width(" ");
        var count = words.Count;
        if (count == 0)
            return [];

        // best[i, l]: the least cost of setting the words from i on, starting on line l.
        var best = new float[count + 1, narrowed + 1];
        var upTo = new int[count + 1, narrowed + 1];
        for (var i = count - 1; i >= 0; i--)
        {
            for (var l = 0; l <= narrowed; l++)
            {
                var width = measure(l);
                var after = Math.Min(l + 1, narrowed);
                best[i, l] = float.MaxValue;

                var length = 0f;
                var gaps = 0;
                for (var j = i; j < count; j++)
                {
                    if (j > i && words[j - 1].SpaceAfter)
                    {
                        length += space;
                        gaps++;
                    }

                    length += words[j].Width;
                    if (length - gaps * space * (1 - TIGHTEST) > width && j > i)
                        break;

                    float cost;
                    if (j == count - 1)
                    {
                        // The last line may be short, though a word on its own is best avoided.
                        cost = j == i && count > 1 ? 1 : 0;
                    }
                    else if (gaps == 0)
                    {
                        cost = 100;
                    }
                    else
                    {
                        var stretch = (width - length) / (gaps * space);
                        cost = stretch * stretch;
                    }

                    // A little for each line, so that no more are used than are needed.
                    var total = cost + 0.05f + best[j + 1, after];
                    if (total < best[i, l])
                    {
                        best[i, l] = total;
                        upTo[i, l] = j + 1;
                    }
                }
            }
        }

        var lines = new List<BookLine>();
        for (int i = 0, l = 0; i < count; l = Math.Min(l + 1, narrowed))
        {
            var end = upTo[i, l];
            lines.Add(new BookLine(words.GetRange(i, end - i), end == count));
            i = end;
        }

        return lines;
    }

    // A line can end at a space, or after a hyphen or a dash inside a word. A word wider than a line is cut up.
    private static List<BookWord> Words(string text, BookFont font, float widest)
    {
        var words = new List<BookWord>();
        foreach (var word in text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            var start = 0;
            for (var i = 1; i < word.Length - 1; i++)
            {
                if (word[i] is '-' or '—' or '–' && char.IsLetterOrDigit(word[i + 1]))
                {
                    Add(word[start..(i + 1)], false);
                    start = i + 1;
                }
            }

            Add(word[start..], true);
        }

        return words;

        void Add(string part, bool spaceAfter)
        {
            var width = font.Width(part);
            if (width <= widest)
            {
                words.Add(new BookWord(part, width, spaceAfter));
                return;
            }

            var piece = new StringBuilder();
            foreach (var rune in part.EnumerateRunes())
            {
                if (piece.Length > 0 && font.Width(piece + rune.ToString()) > widest)
                {
                    words.Add(new BookWord(piece.ToString(), font.Width(piece.ToString()), false));
                    piece.Clear();
                }

                piece.Append(rune.ToString());
            }

            words.Add(new BookWord(piece.ToString(), font.Width(piece.ToString()), spaceAfter));
        }
    }
}

using SkiaSharp;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Export.Interfaces;
using Cervantes.Services.Export.Models;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Export.Implementations;

public class BookService : IBookService
{
    private const int NAMES_LISTED = 3;

    private static readonly string[] Wanted = ["Garamond", "Palatino Linotype", "Georgia", "Cambria", "Times New Roman"];

    private IReadOnlyList<string>? _typefaces;

    public IReadOnlyList<string> Typefaces => _typefaces ??= FindTypefaces();

    public BookContent Gather(
        string title,
        byte[]? cover,
        ChapterDto? first,
        IEnumerable<ChapterDto> chapters,
        IEnumerable<SceneDto> scenes,
        IEnumerable<CharacterDto> characters,
        IEnumerable<NoteDto> notes,
        IEnumerable<(ICanvasCard From, ICanvasCard To)> arrows)
    {
        var joins = arrows.ToList();
        var all = chapters.ToList();
        var warnings = new List<string>();
        var ordered = first is null ? [] : Walk(first, joins, warnings);
        var number = ordered.Select((chapter, i) => (chapter, i)).ToDictionary(x => x.chapter, x => x.i + 1);

        // A blank card that was never written on is nothing to miss.
        var leftOut = all.Where(x => !number.ContainsKey(x) && !x.IsBlank).Select(x => x.DisplayName).ToList();
        if (first is not null && leftOut.Count > 0)
        {
            warnings.Insert(0, leftOut.Count == 1
                ? $"{Named(leftOut)} isn't joined to Start by arrows, so it is left out."
                : $"{Named(leftOut)} aren't joined to Start by arrows, so they are left out.");
        }

        // Which chapters each scene is in, which scenes each character is in, and who is in each scene.
        var chaptersOf = joins.Where(x => x is (SceneDto, ChapterDto))
            .ToLookup(x => (SceneDto)x.From, x => (ChapterDto)x.To);
        var scenesOf = joins.Where(x => x is (CharacterDto, SceneDto))
            .ToLookup(x => (CharacterDto)x.From, x => (SceneDto)x.To);
        var castOf = joins.Where(x => x is (CharacterDto, SceneDto))
            .ToLookup(x => (SceneDto)x.To, x => (CharacterDto)x.From);

        // The notes attached to each card, in the order they lie on the canvas.
        var notesOn = joins.Where(x => x.From is NoteDto)
            .OrderBy(x => ((NoteDto)x.From).Top).ThenBy(x => ((NoteDto)x.From).Left)
            .ToLookup(x => x.To, x => (NoteDto)x.From);

        List<BookField> NotesOf(ICanvasCard card) => notesOn[card].Distinct()
            .Where(x => !string.IsNullOrWhiteSpace(x.Text))
            .Select(x => new BookField($"Note: {x.DisplayName}", x.Text!.Trim()))
            .ToList();

        List<int> Numbers(IEnumerable<ChapterDto> of) =>
            of.Where(number.ContainsKey).Select(x => number[x]).Distinct().Order().ToList();

        static int FirstOf(List<int> numbers) => numbers.Count > 0 ? numbers[0] : int.MaxValue;

        var people = characters.Where(x => !x.IsBlank)
            .Select(x => (Character: x, In: Numbers(scenesOf[x].SelectMany(scene => chaptersOf[scene]))))
            .OrderBy(x => FirstOf(x.In)).ThenBy(x => x.Character.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => new BookEntry(x.Character.DisplayName, ChapterList(x.In), Fields(
                ("Appearance", x.Character.PhysicalDescription),
                ("Speech", x.Character.SpeakingStyle),
                ("Mannerisms", x.Character.Mannerisms),
                ("Arc", x.Character.Arc),
                ("Also", x.Character.Miscellaneous)).Concat(NotesOf(x.Character)).ToList()))
            .ToList();

        var places = scenes.Where(x => !x.IsBlank)
            .Select(x => (Scene: x, In: Numbers(chaptersOf[x])))
            .OrderBy(x => FirstOf(x.In)).ThenBy(x => x.Scene.Top).ThenBy(x => x.Scene.Left)
            .Select(x =>
            {
                var cast = string.Join(", ", castOf[x.Scene].Select(c => c.DisplayName).Order(StringComparer.CurrentCultureIgnoreCase));
                var where = string.Join(" · ", new[] { ChapterList(x.In), cast.Length > 0 ? $"With {cast}" : "" }
                    .Where(part => part.Length > 0));
                return new BookEntry(x.Scene.DisplayName, where, Fields((null, x.Scene.Description)).Concat(NotesOf(x.Scene)).ToList());
            })
            .ToList();

        var written = ordered
            .Select((x, i) => new BookChapter(
                string.IsNullOrWhiteSpace(x.Name) ? $"Chapter {i + 1}" : x.Name.Trim(), x.Text ?? string.Empty, x.WordCount))
            .ToList();

        // Where a chapter has a number in the book, a note says which.
        string Target(ICanvasCard card) => card is ChapterDto chapter && number.TryGetValue(chapter, out var n)
            ? $"Chapter {n}, “{chapter.DisplayName}”"
            : NoteText.Target(card);

        var jottings = notes.Where(x => !x.IsBlank)
            .OrderBy(x => x.Top).ThenBy(x => x.Left)
            .Select(x => new BookEntry(
                x.DisplayName,
                NoteText.AttachedTo(joins.Where(j => j.From == x).Select(j => Target(j.To)).Distinct()),
                Fields((null, x.Text))))
            .ToList();

        return new BookContent(title, cover, written, people, places, warnings, jottings);
    }

    public BookLayout Compose(BookContent content, BookOptions options) => new BookTypesetter(content, options, Typefaces).Set();

    /// <summary>
    /// Follows the arrows from chapter to chapter. Where the path forks, the branches are taken from the top of the
    /// canvas down, each as far as it goes; a chapter several lead to waits for all of them; and a loop is not gone
    /// round again.
    /// </summary>
    internal static List<ChapterDto> Walk(ChapterDto first, List<(ICanvasCard From, ICanvasCard To)> joins, List<string> notes)
    {
        var next = joins.Where(x => x is (ChapterDto, ChapterDto))
            .ToLookup(x => (ChapterDto)x.From, x => (ChapterDto)x.To);
        List<ChapterDto> After(ChapterDto chapter) =>
            next[chapter].Distinct().OrderBy(x => x.Top).ThenBy(x => x.Left).ToList();

        // Down every path once, to find the arrows that lead back to a chapter already on the way.
        var loops = new HashSet<(ChapterDto From, ChapterDto To)>();
        var onPath = new HashSet<ChapterDto> { first };
        var seen = new HashSet<ChapterDto> { first };
        var path = new Stack<(ChapterDto Chapter, Queue<ChapterDto> Left)>();
        path.Push((first, new Queue<ChapterDto>(After(first))));
        while (path.Count > 0)
        {
            var (chapter, left) = path.Peek();
            if (!left.TryDequeue(out var to))
            {
                path.Pop();
                onPath.Remove(chapter);
            }
            else if (onPath.Contains(to))
            {
                loops.Add((chapter, to));
            }
            else if (seen.Add(to))
            {
                onPath.Add(to);
                path.Push((to, new Queue<ChapterDto>(After(to))));
            }
        }

        var waiting = seen.SelectMany(from => After(from).Where(to => !loops.Contains((from, to))))
            .GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());

        var ordered = new List<ChapterDto>();
        var forks = new List<string>();
        var ready = new Stack<ChapterDto>();
        ready.Push(first);
        while (ready.TryPop(out var chapter))
        {
            ordered.Add(chapter);

            var after = After(chapter).Where(to => !loops.Contains((chapter, to))).ToList();
            if (after.Count > 1)
                forks.Add(chapter.DisplayName);

            // Pushed last first, so that the topmost is taken next.
            foreach (var to in Enumerable.Reverse(after))
            {
                if (--waiting[to] == 0)
                    ready.Push(to);
            }
        }

        if (forks.Count > 0)
            notes.Add($"The path forks after {Named(forks)}. Branches are printed from the top of the canvas down.");
        if (loops.Count > 0)
            notes.Add($"Arrows loop back to {Named(loops.Select(x => x.To.DisplayName).Distinct().ToList())}. Each chapter is printed once.");

        return ordered;
    }

    private static string Named(IReadOnlyList<string> names)
    {
        var quoted = names.Take(NAMES_LISTED).Select(x => $"“{x}”").ToList();
        if (names.Count > NAMES_LISTED)
            quoted.Add($"{names.Count - NAMES_LISTED} more");

        return quoted.Count == 1 ? quoted[0] : $"{string.Join(", ", quoted.SkipLast(1))} and {quoted[^1]}";
    }

    /// <summary>"Chapters 1–3, 8", or nothing for none.</summary>
    private static string ChapterList(List<int> numbers)
    {
        if (numbers.Count == 0)
            return string.Empty;

        var runs = new List<string>();
        for (var i = 0; i < numbers.Count; i++)
        {
            var start = i;
            while (i + 1 < numbers.Count && numbers[i + 1] == numbers[i] + 1)
                i++;

            if (i - start >= 2)
                runs.Add($"{numbers[start]}–{numbers[i]}");
            else
                runs.AddRange(numbers.GetRange(start, i - start + 1).Select(x => x.ToString()));
        }

        return $"{(numbers.Count == 1 ? "Chapter" : "Chapters")} {string.Join(", ", runs)}";
    }

    private static List<BookField> Fields(params (string? Label, string? Text)[] fields) =>
        fields.Where(x => !string.IsNullOrWhiteSpace(x.Text)).Select(x => new BookField(x.Label, x.Text!.Trim())).ToList();

    private static List<string> FindTypefaces()
    {
        var found = Wanted.Where(name =>
        {
            using var face = SKTypeface.FromFamilyName(name);
            return string.Equals(face?.FamilyName, name, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        // Whatever the computer sets by default, if it has none of them.
        if (found.Count == 0)
            found.Add(SKTypeface.Default.FamilyName);

        return found;
    }
}

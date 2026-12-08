using System.Runtime.InteropServices;

namespace Cervantes.App.Support.Spelling;

/// <summary>
/// Spelling for the whole program: the engine, the names that count as words, and what has been checked already.
/// </summary>
public static class Speller
{
    // Texts are checked a paragraph at a time, so that writing in a long chapter checks only the one being written.
    private const int REMEMBERED_PARAGRAPHS = 4000;

    private static readonly Dictionary<string, IReadOnlyList<SpellingMistake>> Checked = [];

    private static ISpellEngine? _engine;
    private static bool _looked;
    private static bool _isOn = true;
    private static HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>What was a mistake may no longer be one: check again.</summary>
    public static event Action? Changed;

    /// <summary>Null where there is nothing to check spelling with, and then nothing is marked.</summary>
    public static ISpellEngine? Engine
    {
        get
        {
            if (!_looked)
            {
                _looked = true;
                _engine = OperatingSystem.IsWindows() ? WindowsSpellEngine.TryCreate() : null;
            }

            return _engine;
        }
        set
        {
            _looked = true;
            _engine = value;
            Recheck();
        }
    }

    /// <summary>Off while the open story is one that is not to be checked: nothing is then a mistake.</summary>
    public static bool IsOn
    {
        get => _isOn;
        set
        {
            if (_isOn == value)
                return;

            _isOn = value;
            Changed?.Invoke();
        }
    }

    /// <summary>The mistakes in a paragraph, their places counted from its start.</summary>
    public static IEnumerable<SpellingMistake> Check(string paragraph)
    {
        if (!IsOn || string.IsNullOrWhiteSpace(paragraph) || Engine is not { } engine)
            return [];

        if (!Checked.TryGetValue(paragraph, out var mistakes))
        {
            try
            {
                mistakes = engine.Check(paragraph);
            }
            catch (COMException)
            {
                return [];
            }

            if (Checked.Count >= REMEMBERED_PARAGRAPHS)
                Checked.Clear();
            Checked[paragraph] = mistakes;
        }

        return mistakes.Where(x => x.Fix == SpellingFix.Delete || !IsName(paragraph.AsSpan(x.Start, x.Length)));
    }

    public static IReadOnlyList<string> Suggest(string word)
    {
        try
        {
            return Engine?.Suggest(word) ?? [];
        }
        catch (COMException)
        {
            return [];
        }
    }

    public static void Add(string word) => Learn(word, (engine, x) => engine.Add(x));

    public static void Ignore(string word) => Learn(word, (engine, x) => engine.Ignore(x));

    /// <summary>The names whose words count as spelled right, in place of any given before.</summary>
    public static void AcceptNames(IEnumerable<string?> names)
    {
        var words = names
            .SelectMany(x => Words(x ?? string.Empty))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (words.SetEquals(_names))
            return;

        _names = words;
        Changed?.Invoke();
    }

    // A name, whose it is ("Ana's"), or names hyphenated together.
    private static bool IsName(ReadOnlySpan<char> word)
    {
        if (_names.Count == 0)
            return false;

        var plain = word.ToString().Replace('’', '\'').TrimEnd('\'');
        if (plain.EndsWith("'s", StringComparison.OrdinalIgnoreCase))
            plain = plain[..^2];

        var parts = Words(plain).ToList();
        return parts.Count > 0 && parts.All(_names.Contains);
    }

    // Runs of letters and digits, with any apostrophes inside them.
    private static IEnumerable<string> Words(string text)
    {
        var plain = text.Replace('’', '\'');
        var start = 0;
        for (var i = 0; i <= plain.Length; i++)
        {
            if (i < plain.Length && (char.IsLetterOrDigit(plain[i]) || plain[i] == '\''))
                continue;

            var word = plain[start..i].Trim('\'');
            if (word.Length > 0)
                yield return word;
            start = i + 1;
        }
    }

    private static void Learn(string word, Action<ISpellEngine, string> how)
    {
        if (Engine is not { } engine)
            return;

        try
        {
            how(engine, word);
        }
        catch (COMException)
        {
            return;
        }

        Recheck();
    }

    private static void Recheck()
    {
        Checked.Clear();
        Changed?.Invoke();
    }
}

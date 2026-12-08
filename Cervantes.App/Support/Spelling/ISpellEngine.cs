namespace Cervantes.App.Support.Spelling;

/// <summary>What putting a mistake right takes.</summary>
public enum SpellingFix
{
    /// <summary>Choose one of the suggestions.</summary>
    Suggest,

    /// <summary>There is one right answer: <see cref="SpellingMistake.Replacement"/>.</summary>
    Replace,

    /// <summary>The word should not be there, as when it is written twice.</summary>
    Delete
}

/// <summary>A misspelled stretch of a text.</summary>
public record SpellingMistake(int Start, int Length, SpellingFix Fix = SpellingFix.Suggest, string? Replacement = null)
{
    public int End => Start + Length;
}

/// <summary>Whatever knows how words are spelled.</summary>
public interface ISpellEngine
{
    IReadOnlyList<SpellingMistake> Check(string text);

    IReadOnlyList<string> Suggest(string word);

    /// <summary>Counts the word as spelled right from now on.</summary>
    void Add(string word);

    /// <summary>Counts the word as spelled right until the program is closed.</summary>
    void Ignore(string word);
}

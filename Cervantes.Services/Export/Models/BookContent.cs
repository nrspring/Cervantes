namespace Cervantes.Services.Export.Models;

/// <summary>What goes into a book, taken from a draft: text only, so that it can be set away from the canvas.</summary>
/// <param name="Notes">What the writer should know about how the arrows were followed.</param>
/// <param name="NoteEntries">The story's notes, for the appendix, each with what it is attached to.</param>
public record BookContent(
    string Title,
    byte[]? Cover,
    IReadOnlyList<BookChapter> Chapters,
    IReadOnlyList<BookEntry> Characters,
    IReadOnlyList<BookEntry> Scenes,
    IReadOnlyList<string> Notes,
    IReadOnlyList<BookEntry> NoteEntries);

public record BookChapter(string Title, string Text, int Words);

/// <summary>A character or a scene in the appendix.</summary>
/// <param name="Where">The chapters it is in, and for a scene who is there.</param>
public record BookEntry(string Name, string Where, IReadOnlyList<BookField> Fields);

/// <param name="Label">Null where the text speaks for itself.</param>
public record BookField(string? Label, string Text);

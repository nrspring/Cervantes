using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Export.Implementations;

/// <summary>How a note and what it is attached to are put into words, in a PDF and in the text files.</summary>
internal static class NoteText
{
    /// <summary>"Scene “Name”", for what a note is attached to.</summary>
    public static string Target(ICanvasCard card) => card switch
    {
        SceneDto scene => $"Scene “{scene.DisplayName}”",
        CharacterDto character => $"Character “{character.DisplayName}”",
        ChapterDto chapter => $"Chapter “{chapter.DisplayName}”",
        _ => card.Name ?? string.Empty
    };

    /// <summary>"Attached to Scene “A”; Chapter “B”", or that it is attached to nothing.</summary>
    public static string AttachedTo(IEnumerable<string> targets)
    {
        var list = targets.ToList();
        return list.Count == 0 ? "Not attached to anything" : $"Attached to {string.Join("; ", list)}";
    }

    /// <summary>The note as it reads under the thing it is attached to: its name, then what it says.</summary>
    public static string Block(NoteDto note) => string.IsNullOrWhiteSpace(note.Text)
        ? note.DisplayName
        : $"{note.DisplayName}\r\n{note.Text.ReplaceLineEndings("\r\n").TrimEnd()}";
}

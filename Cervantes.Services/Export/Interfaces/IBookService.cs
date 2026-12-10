using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Export.Implementations;
using Cervantes.Services.Export.Models;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Export.Interfaces;

/// <summary>Makes a book of a draft.</summary>
public interface IBookService
{
    /// <summary>The typefaces a book can be set in that this computer has.</summary>
    IReadOnlyList<string> Typefaces { get; }

    /// <summary>
    /// The chapters in the order the arrows give them from <paramref name="first"/>, the one Start points to, with
    /// the characters, scenes and notes for the appendix. Without a first chapter there are none.
    /// </summary>
    BookContent Gather(
        string title,
        byte[]? cover,
        ChapterDto? first,
        IEnumerable<ChapterDto> chapters,
        IEnumerable<SceneDto> scenes,
        IEnumerable<CharacterDto> characters,
        IEnumerable<NoteDto> notes,
        IEnumerable<(ICanvasCard From, ICanvasCard To)> arrows);

    /// <summary>Lays the book out in pages, ready to be looked at or saved. Safe to call off the UI thread.</summary>
    BookLayout Compose(BookContent content, BookOptions options);
}

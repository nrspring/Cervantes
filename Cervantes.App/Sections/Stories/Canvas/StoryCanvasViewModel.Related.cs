using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// What is lit up beside the card under the pointer: the cards it is tied to. A character lights its scenes and the
/// chapters they are in; a scene its characters and chapters; a chapter its scenes and their characters. A note lights
/// what it is attached to, and each of those lights its notes.
/// </summary>
public partial class StoryCanvasViewModel
{
    [ObservableProperty]
    private IReadOnlyList<ICanvasCard> related = [];

    /// <summary>Lights the cards tied to <paramref name="card"/>, or none, for no card.</summary>
    public void Highlight(ICanvasCard? card) => Related = card switch
    {
        CharacterDto character => [.. Through(character), .. NotesOn(character)],
        SceneDto scene => [.. CharactersOf(scene), .. ChaptersOf(scene), .. NotesOn(scene)],
        ChapterDto chapter => [.. Through(chapter), .. NotesOn(chapter)],
        NoteDto note => [.. Arrows.Where(x => x.From == note).Select(x => x.To)],
        _ => []
    };

    private IEnumerable<ICanvasCard> NotesOn(ICanvasCard card) =>
        Arrows.Where(x => x.To == card).Select(x => x.From).OfType<NoteDto>();

    // A character's scenes, with the chapters the scenes are in; a chapter's scenes, with the scenes' characters.
    private List<ICanvasCard> Through(ICanvasCard card)
    {
        var scenes = Arrows
            .Where(x => x is { From: CharacterDto, To: SceneDto } && x.From == card
                || x is { From: SceneDto, To: ChapterDto } && x.To == card)
            .Select(x => x.From == card ? x.To : x.From)
            .OfType<SceneDto>()
            .Distinct()
            .ToList();

        var others = card is CharacterDto
            ? scenes.SelectMany(ChaptersOf).Cast<ICanvasCard>()
            : scenes.SelectMany(CharactersOf);

        return [.. scenes, .. others.Distinct()];
    }

    private IEnumerable<CharacterDto> CharactersOf(SceneDto scene) =>
        Arrows.Where(x => x.To == scene).Select(x => x.From).OfType<CharacterDto>();

    private IEnumerable<ChapterDto> ChaptersOf(SceneDto scene) =>
        Arrows.Where(x => x.From == scene).Select(x => x.To).OfType<ChapterDto>();
}

namespace Cervantes.Services.Notes.Dto;

/// <summary>What a note can be attached to.</summary>
public enum NoteTarget
{
    Scene,
    Character,
    Chapter
}

/// <summary>
/// A stored arrow from a note to what it is attached to: the id is of a scene, a character or a chapter as
/// <c>Target</c> says. It is never edited in a form, so it only carries what is drawn.
/// </summary>
public record NoteLinkDto(int NoteLinkId, int NoteId, int FromAnchor, NoteTarget Target, int TargetId, int ToAnchor);

namespace Cervantes.App.Sections.Stories.Unsaved;

/// <summary>
/// One unsaved thing as <see cref="UnsavedCard"/> lists it. <c>Place</c> is the story and draft it is in, if it is in
/// one.
/// </summary>
public sealed record UnsavedItem(string Kind, string Name, string? Place)
{
    public bool IsStory => Kind == "Story";
    public bool IsDraft => Kind == "Draft";
    public bool IsScene => Kind == "Scene";
    public bool IsCharacter => Kind == "Character";
    public bool IsChapter => Kind == "Chapter";
    public bool IsNote => Kind == "Note";
}

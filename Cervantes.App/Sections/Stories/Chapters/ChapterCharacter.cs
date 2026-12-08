using Cervantes.Services.Characters.Dto;

namespace Cervantes.App.Sections.Stories.Chapters;

/// <summary>A character in a chapter, and which of the chapter's scenes put them there.</summary>
public sealed record ChapterCharacter(CharacterDto Character, string SceneNames);

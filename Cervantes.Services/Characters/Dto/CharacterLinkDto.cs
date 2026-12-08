namespace Cervantes.Services.Characters.Dto;

/// <summary>A stored arrow from a character to a scene. It is never edited in a form, so it only carries what is drawn.</summary>
public record CharacterLinkDto(int CharacterLinkId, int CharacterId, int FromAnchor, int SceneId, int ToAnchor);

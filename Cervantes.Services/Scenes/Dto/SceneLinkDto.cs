namespace Cervantes.Services.Scenes.Dto;

/// <summary>A stored arrow between two scenes. It is never edited in a form, so it only carries what is drawn.</summary>
public record SceneLinkDto(int SceneLinkId, int FromSceneId, int FromAnchor, int ToSceneId, int ToAnchor);

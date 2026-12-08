namespace Cervantes.Services.Chapters.Dto;

/// <summary>A stored arrow from a scene to a chapter. It is never edited in a form, so it only carries what is drawn.</summary>
public record SceneChapterLinkDto(int SceneChapterLinkId, int SceneId, int FromAnchor, int ChapterId, int ToAnchor);

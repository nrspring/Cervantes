namespace Cervantes.Services.Chapters.Dto;

/// <summary>A stored arrow between two chapters. It is never edited in a form, so it only carries what is drawn.</summary>
public record ChapterLinkDto(int ChapterLinkId, int FromChapterId, int FromAnchor, int ToChapterId, int ToAnchor);

using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Interfaces;

public interface IChapterLinkService
{
    /// <summary>The arrows between the draft's chapters.</summary>
    Task<List<ChapterLinkDto>> GetLinks(int draftId);

    /// <summary>
    /// Stores an arrow from one chapter to another. If there already is one going that way, it is moved to these anchors
    /// instead. A new arrow that would give a chapter a second one to follow, or make a loop of chapters, is refused (see
    /// <see cref="ChapterPaths"/>). The arrow is returned when the database accepted it.
    /// </summary>
    Task<(OperationResult Result, ChapterLinkDto? Link)> Connect(int fromChapterId, int fromAnchor, int toChapterId, int toAnchor);

    Task<OperationResult> Delete(int chapterLinkId);
}

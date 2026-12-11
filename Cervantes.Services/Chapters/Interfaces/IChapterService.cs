using Cervantes.Mvvm.Interfaces;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Interfaces;

public interface IChapterService
{
    Task<List<ChapterDto>> GetChapters(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>The saved chapter's versions in the story's drafts, itself included, as draft id to chapter id.</summary>
    Task<Dictionary<int, int>> GetVersions(int chapterId);

    /// <summary>A blank chapter for the draft, not yet saved.</summary>
    Task<ChapterDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>Stores everything about the chapter, its place on the canvas included.</summary>
    Task<OperationResult> SaveItem(ChapterDto item);

    /// <summary>Stores only where the card is, leaving unsaved changes to the name and text unsaved.</summary>
    Task<OperationResult> SavePosition(ChapterDto item);

    Task<OperationResult> DeleteChapter(ChapterDto item);
}

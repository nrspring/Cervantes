using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Implementations;

public class ChapterLinkService(IChapterRepository chapterRepository, IChapterLinkRepository linkRepository) : IChapterLinkService
{
    public async Task<List<ChapterLinkDto>> GetLinks(int draftId)
    {
        var chapters = (await chapterRepository.GetAllItems()).Where(x => x.DraftId == draftId).Select(x => x.ChapterId).ToHashSet();

        return (await linkRepository.GetAllItems())
            .Where(x => chapters.Contains(x.FromChapterId))
            .OrderBy(x => x.ChapterLinkId)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(OperationResult Result, ChapterLinkDto? Link)> Connect(
        int fromChapterId, int fromAnchor, int toChapterId, int toAnchor)
    {
        var chapters = await chapterRepository.GetAllItems();
        var from = chapters.FirstOrDefault(x => x.ChapterId == fromChapterId);
        var to = chapters.FirstOrDefault(x => x.ChapterId == toChapterId);

        if (from is null || to is null)
            return (OperationResult.Refused("One of the chapters is no longer in the database."), null);

        // The database cannot check this one by itself.
        if (from.DraftId != to.DraftId)
            return (OperationResult.Refused("An arrow joins two chapters of the same draft."), null);

        var links = await linkRepository.GetAllItems();
        var stored = links.FirstOrDefault(x => x.FromChapterId == fromChapterId && x.ToChapterId == toChapterId);

        // A new arrow must keep to the rules. One already there may be moved to other anchors whatever it is part of.
        if (stored is null)
        {
            var arrows = links.Select(x => (x.FromChapterId, x.ToChapterId)).ToList();
            var refusal = ChapterPaths.Check(arrows, fromChapterId, toChapterId) switch
            {
                ChapterPathFault.Loop => "That arrow would make an endless loop of chapters.",
                ChapterPathFault.SecondWayOn => "A chapter can lead to only one other. Remove its arrow first.",
                _ => null
            };
            if (refusal is not null)
                return (OperationResult.Refused(refusal), null);
        }

        // A new object, so the cached row is not changed if the database refuses.
        var link = new ChapterLink
        {
            ChapterLinkId = stored?.ChapterLinkId ?? 0,
            FromChapterId = fromChapterId,
            FromAnchor = fromAnchor,
            ToChapterId = toChapterId,
            ToAnchor = toAnchor,
            InsertTimestamp = stored?.InsertTimestamp ?? default
        };

        try
        {
            await linkRepository.InsertOrUpdate(link);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return (OperationResult.Refused($"The database refused the arrow: {(ex.InnerException ?? ex).Message}"), null);
        }

        return (OperationResult.Success(), ToDto(link));
    }

    public async Task<OperationResult> Delete(int chapterLinkId)
    {
        try
        {
            await linkRepository.DeleteById(chapterLinkId);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The arrow couldn't be removed: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static ChapterLinkDto ToDto(ChapterLink x) =>
        new(x.ChapterLinkId, x.FromChapterId, x.FromAnchor, x.ToChapterId, x.ToAnchor);
}

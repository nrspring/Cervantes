using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Implementations;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Implementations;

public class ChapterService(
    IChapterRepository chapterRepository,
    IChapterLinkRepository linkRepository,
    ISceneChapterLinkRepository sceneLinkRepository,
    INoteLinkRepository noteLinkRepository,
    IStartNodeRepository startNodeRepository,
    IStartNodeService startNodeService,
    INrsDbContextFactory<CervantesContext> contextFactory,
    IDbSettings dbSettings) : IChapterService
{
    public async Task<List<ChapterDto>> GetChapters(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<ChapterDto>();
        foreach (var chapter in (await chapterRepository.GetAllItems()).Where(x => x.DraftId == draftId).OrderBy(x => x.ChapterId))
        {
            var dto = new ChapterDto(updateSubscribers) { Left = chapter.CanvasX, Top = chapter.CanvasY };
            await dto.InitializeFromEntity(chapter, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<Dictionary<int, int>> GetVersions(int chapterId) => CardSources.Versions(
        (await chapterRepository.GetAllItems()).Select(x => (x.ChapterId, x.SourceChapterId, x.DraftId)), chapterId);

    public async Task<ChapterDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dto = new ChapterDto(updateSubscribers);
        await dto.InitializeFromEntity(new Chapter { DraftId = draftId, Name = string.Empty }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(ChapterDto item)
    {
        // What is stored is tidied, not the fields: this runs while the user pauses typing, and must not take away
        // the space or new line they have just typed. Blank text is stored as "none". Only the end of the text is
        // trimmed: an indent on the first line is part of the writing.
        var entity = item.ToEntity();
        entity.Name = item.Name?.Trim() ?? string.Empty;
        entity.Text = string.IsNullOrWhiteSpace(item.Text) ? null : item.Text.TrimEnd();
        entity.CanvasX = item.Left;
        entity.CanvasY = item.Top;

        var isFirstSave = item.IsNew;
        var result = await Store(entity);
        if (!result.Succeeded)
            return result;

        // Before the card is told it is saved: the canvas then looks for the arrow.
        if (isFirstSave)
            await startNodeService.ConnectFirstChapter(entity.DraftId, entity.ChapterId, entity.CanvasX, entity.CanvasY);

        item.ChapterId = entity.ChapterId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return result;
    }

    public async Task<OperationResult> SavePosition(ChapterDto item)
    {
        // A chapter that has never been saved takes its place with it when it is.
        if (item.IsNew)
            return OperationResult.Success();

        var stored = await chapterRepository.GetItem(item.ChapterId);
        if (stored is null)
            return OperationResult.Refused("The chapter is no longer in the database.");

        // A copy, so the cached row is not changed if the database refuses.
        return await Store(new Chapter
        {
            ChapterId = stored.ChapterId,
            DraftId = stored.DraftId,
            Name = stored.Name,
            Text = stored.Text,
            CanvasX = item.Left,
            CanvasY = item.Top,
            InsertTimestamp = stored.InsertTimestamp
        });
    }

    public async Task<OperationResult> DeleteChapter(ChapterDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        try
        {
            await DeleteHandingOnSource(item.ChapterId);
            chapterRepository.ClearCache();

            // The database deleted the chapter's arrows with it, the ones from scenes too.
            linkRepository.ClearCache();
            sceneLinkRepository.ClearCache();
            startNodeRepository.ClearCache();
            noteLinkRepository.ClearCache();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The chapter couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private async Task DeleteHandingOnSource(int chapterId)
    {
        await using var context = contextFactory.CreateDbContextAsync(dbSettings.ConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();

        await CardSources.HandOnChapter(context, chapterId);
        await context.Chapters.Where(x => x.ChapterId == chapterId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    private async Task<OperationResult> Store(Chapter entity)
    {
        try
        {
            await chapterRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the chapter: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }
}

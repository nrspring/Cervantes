using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Implementations;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Drafts.Implementations;

public class DraftService(
    IDraftRepository draftRepository,
    ISceneRepository sceneRepository,
    ISceneLinkRepository linkRepository,
    ICharacterRepository characterRepository,
    ICharacterLinkRepository characterLinkRepository,
    IChapterRepository chapterRepository,
    IChapterLinkRepository chapterLinkRepository,
    ISceneChapterLinkRepository sceneChapterLinkRepository,
    IStartNodeRepository startNodeRepository,
    INoteRepository noteRepository,
    INoteLinkRepository noteLinkRepository,
    INrsDbContextFactory<CervantesContext> contextFactory,
    IDbSettings dbSettings) : IDraftService
{
    public async Task<List<DraftDto>> GetDrafts(int storyId, List<ISendMessage> updateSubscribers)
    {
        var drafts = await Working(storyId);
        if (drafts.Count == 0)
        {
            var first = await CreateNew(storyId, 0, updateSubscribers);
            return (await SaveItem(first)).Succeeded ? [first] : [];
        }

        return await ToDtos(drafts, updateSubscribers);
    }

    public async Task<List<DraftDto>> GetCheckpoints(int storyId, List<ISendMessage> updateSubscribers) =>
        await ToDtos((await Stored(storyId)).Where(x => x.IsCheckpoint).Reverse(), updateSubscribers);

    public async Task<DraftDto> CreateNewCheckpoint(int storyId, string draftName, List<ISendMessage> updateSubscribers)
    {
        var dto = new DraftDto(updateSubscribers);
        await dto.InitializeFromEntity(
            new Draft { StoryId = storyId, Name = $"{draftName}, {DateTime.Now:g}", IsCheckpoint = true }, true);
        return dto;
    }

    private static async Task<List<DraftDto>> ToDtos(IEnumerable<Draft> drafts, List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<DraftDto>();
        foreach (var draft in drafts)
        {
            var dto = new DraftDto(updateSubscribers);
            await dto.InitializeFromEntity(draft, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<DraftDto> CreateNew(int storyId, int existingDrafts, List<ISendMessage> updateSubscribers)
    {
        // "Draft 3" after two drafts, moving on if that name is already taken.
        var taken = (await Stored(storyId)).Select(x => x.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var number = existingDrafts + 1;
        while (taken.Contains($"Draft {number}"))
            number++;

        var dto = new DraftDto(updateSubscribers);
        await dto.InitializeFromEntity(new Draft { StoryId = storyId, Name = $"Draft {number}" }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(DraftDto item, int? copyScenesFromDraftId = null)
    {
        // What is stored is tidied, not the fields: this runs while the user pauses typing, and must not take away
        // the space they have just typed. A blank description is stored as "none".
        var entity = item.ToEntity();
        entity.Name = item.Name?.Trim() ?? string.Empty;
        entity.Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim();
        try
        {
            if (item.IsNew && copyScenesFromDraftId is { } source)
                await InsertAsCopy(entity, source);
            else
                await draftRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the draft: {(ex.InnerException ?? ex).Message}");
        }

        item.DraftId = entity.DraftId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteDraft(DraftDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        if (!item.IsCheckpoint && (await Working(item.StoryId)).Count <= 1)
            return OperationResult.Refused("This is the story's only draft. A story always keeps at least one.");

        try
        {
            await DeleteHandingOnSources(item.DraftId);
            draftRepository.ClearCache();

            // The database deleted everything on the draft's canvas with it, so what is cached is out of date.
            ClearCanvasCaches();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The draft couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private async Task<List<Draft>> Stored(int storyId) =>
        (await draftRepository.GetAllItems()).Where(x => x.StoryId == storyId).OrderBy(x => x.DraftId).ToList();

    /// <summary>The drafts that are worked in.</summary>
    private async Task<List<Draft>> Working(int storyId) => (await Stored(storyId)).Where(x => !x.IsCheckpoint).ToList();

    /// <summary>The repositories save one table at a time, so this uses a context of its own for one transaction.</summary>
    private async Task InsertAsCopy(Draft draft, int sourceDraftId)
    {
        await using var context = contextFactory.CreateDbContextAsync(dbSettings.ConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;
        draft.InsertTimestamp = now;
        context.Drafts.Add(draft);
        await context.SaveChangesAsync();

        var scenes = await context.Scenes.Where(x => x.DraftId == sourceDraftId).OrderBy(x => x.SceneId).ToListAsync();
        var copies = scenes.ToDictionary(x => x.SceneId, x => new Scene
        {
            DraftId = draft.DraftId,
            SourceSceneId = x.SceneId,
            Name = x.Name,
            Description = x.Description,
            CanvasX = x.CanvasX,
            CanvasY = x.CanvasY,
            InsertTimestamp = now
        });
        context.Scenes.AddRange(scenes.Select(x => copies[x.SceneId]));
        await context.SaveChangesAsync();

        // The arrows come too, joining the copies. The copies have their ids now that they are saved.
        var sourceIds = copies.Keys.ToList();
        var links = await context.SceneLinks.Where(x => sourceIds.Contains(x.FromSceneId)).OrderBy(x => x.SceneLinkId).ToListAsync();
        foreach (var link in links)
        {
            context.SceneLinks.Add(new SceneLink
            {
                FromSceneId = copies[link.FromSceneId].SceneId,
                FromAnchor = link.FromAnchor,
                ToSceneId = copies[link.ToSceneId].SceneId,
                ToAnchor = link.ToAnchor,
                InsertTimestamp = now
            });
        }

        var characters = await context.Characters.Where(x => x.DraftId == sourceDraftId).OrderBy(x => x.CharacterId).ToListAsync();
        var cast = characters.ToDictionary(x => x.CharacterId, x => new Character
        {
            DraftId = draft.DraftId,
            SourceCharacterId = x.CharacterId,
            Name = x.Name,
            PhysicalDescription = x.PhysicalDescription,
            SpeakingStyle = x.SpeakingStyle,
            Mannerisms = x.Mannerisms,
            Arc = x.Arc,
            Miscellaneous = x.Miscellaneous,
            CanvasX = x.CanvasX,
            CanvasY = x.CanvasY,
            InsertTimestamp = now
        });
        context.Characters.AddRange(characters.Select(x => cast[x.CharacterId]));
        await context.SaveChangesAsync();

        var castIds = cast.Keys.ToList();
        var characterLinks = await context.CharacterLinks.Where(x => castIds.Contains(x.CharacterId)).OrderBy(x => x.CharacterLinkId).ToListAsync();
        foreach (var link in characterLinks)
        {
            context.CharacterLinks.Add(new CharacterLink
            {
                CharacterId = cast[link.CharacterId].CharacterId,
                FromAnchor = link.FromAnchor,
                SceneId = copies[link.SceneId].SceneId,
                ToAnchor = link.ToAnchor,
                InsertTimestamp = now
            });
        }

        var chapters = await context.Chapters.Where(x => x.DraftId == sourceDraftId).OrderBy(x => x.ChapterId).ToListAsync();
        var book = chapters.ToDictionary(x => x.ChapterId, x => new Chapter
        {
            DraftId = draft.DraftId,
            SourceChapterId = x.ChapterId,
            Name = x.Name,
            Text = x.Text,
            CanvasX = x.CanvasX,
            CanvasY = x.CanvasY,
            InsertTimestamp = now
        });
        context.Chapters.AddRange(chapters.Select(x => book[x.ChapterId]));
        await context.SaveChangesAsync();

        var chapterIds = book.Keys.ToList();
        var chapterLinks = await context.ChapterLinks.Where(x => chapterIds.Contains(x.FromChapterId)).OrderBy(x => x.ChapterLinkId).ToListAsync();
        foreach (var link in chapterLinks)
        {
            context.ChapterLinks.Add(new ChapterLink
            {
                FromChapterId = book[link.FromChapterId].ChapterId,
                FromAnchor = link.FromAnchor,
                ToChapterId = book[link.ToChapterId].ChapterId,
                ToAnchor = link.ToAnchor,
                InsertTimestamp = now
            });
        }

        var sceneChapterLinks = await context.SceneChapterLinks.Where(x => sourceIds.Contains(x.SceneId)).OrderBy(x => x.SceneChapterLinkId).ToListAsync();
        foreach (var link in sceneChapterLinks)
        {
            context.SceneChapterLinks.Add(new SceneChapterLink
            {
                SceneId = copies[link.SceneId].SceneId,
                FromAnchor = link.FromAnchor,
                ChapterId = book[link.ChapterId].ChapterId,
                ToAnchor = link.ToAnchor,
                InsertTimestamp = now
            });
        }

        // The notes come too, attached to the copies of what they were attached to.
        var notes = await context.Notes.Where(x => x.DraftId == sourceDraftId).OrderBy(x => x.NoteId).ToListAsync();
        var jotted = notes.ToDictionary(x => x.NoteId, x => new Note
        {
            DraftId = draft.DraftId,
            Name = x.Name,
            Text = x.Text,
            CanvasX = x.CanvasX,
            CanvasY = x.CanvasY,
            InsertTimestamp = now
        });
        context.Notes.AddRange(notes.Select(x => jotted[x.NoteId]));
        await context.SaveChangesAsync();

        var noteIds = jotted.Keys.ToList();
        var noteLinks = await context.NoteLinks.Where(x => noteIds.Contains(x.NoteId)).OrderBy(x => x.NoteLinkId).ToListAsync();
        foreach (var link in noteLinks)
        {
            context.NoteLinks.Add(new NoteLink
            {
                NoteId = jotted[link.NoteId].NoteId,
                FromAnchor = link.FromAnchor,
                SceneId = link.SceneId is { } sceneId ? copies[sceneId].SceneId : null,
                CharacterId = link.CharacterId is { } characterId ? cast[characterId].CharacterId : null,
                ChapterId = link.ChapterId is { } chapterId ? book[chapterId].ChapterId : null,
                ToAnchor = link.ToAnchor,
                InsertTimestamp = now
            });
        }

        // The Start card comes too, its arrow going to the copy of the chapter.
        if (await context.StartNodes.FirstOrDefaultAsync(x => x.DraftId == sourceDraftId) is { } start)
        {
            context.StartNodes.Add(new StartNode
            {
                DraftId = draft.DraftId,
                CanvasX = start.CanvasX,
                CanvasY = start.CanvasY,
                ChapterId = start.ChapterId is { } first ? book[first].ChapterId : null,
                FromAnchor = start.FromAnchor,
                ToAnchor = start.ToAnchor,
                InsertTimestamp = now
            });
        }
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        draftRepository.ClearCache();
        ClearCanvasCaches();
    }

    private async Task DeleteHandingOnSources(int draftId)
    {
        await using var context = contextFactory.CreateDbContextAsync(dbSettings.ConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();

        foreach (var id in await context.Scenes.Where(x => x.DraftId == draftId).Select(x => x.SceneId).ToListAsync())
            await CardSources.HandOnScene(context, id);
        foreach (var id in await context.Characters.Where(x => x.DraftId == draftId).Select(x => x.CharacterId).ToListAsync())
            await CardSources.HandOnCharacter(context, id);
        foreach (var id in await context.Chapters.Where(x => x.DraftId == draftId).Select(x => x.ChapterId).ToListAsync())
            await CardSources.HandOnChapter(context, id);

        await context.Drafts.Where(x => x.DraftId == draftId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    private void ClearCanvasCaches()
    {
        sceneRepository.ClearCache();
        linkRepository.ClearCache();
        characterRepository.ClearCache();
        characterLinkRepository.ClearCache();
        chapterRepository.ClearCache();
        chapterLinkRepository.ClearCache();
        sceneChapterLinkRepository.ClearCache();
        startNodeRepository.ClearCache();
        noteRepository.ClearCache();
        noteLinkRepository.ClearCache();
    }
}

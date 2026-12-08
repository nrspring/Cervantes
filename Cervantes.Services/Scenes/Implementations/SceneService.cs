using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NRS.Data.Sqlite.Interfaces;
using NRS.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Implementations;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Scenes.Implementations;

public class SceneService(
    ISceneRepository sceneRepository,
    ISceneLinkRepository linkRepository,
    ICharacterLinkRepository characterLinkRepository,
    ISceneChapterLinkRepository chapterLinkRepository,
    INrsDbContextFactory<CervantesContext> contextFactory,
    IDbSettings dbSettings) : ISceneService
{
    public async Task<List<SceneDto>> GetScenes(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<SceneDto>();
        foreach (var scene in (await sceneRepository.GetAllItems()).Where(x => x.DraftId == draftId).OrderBy(x => x.SceneId))
        {
            var dto = new SceneDto(updateSubscribers) { Left = scene.CanvasX, Top = scene.CanvasY };
            await dto.InitializeFromEntity(scene, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<Dictionary<int, int>> GetVersions(int sceneId) => CardSources.Versions(
        (await sceneRepository.GetAllItems()).Select(x => (x.SceneId, x.SourceSceneId, x.DraftId)), sceneId);

    public async Task<SceneDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dto = new SceneDto(updateSubscribers);
        await dto.InitializeFromEntity(new Scene { DraftId = draftId, Name = string.Empty }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(SceneDto item)
    {
        // Normalize before mapping so the entity, the change baseline and the field the user is
        // looking at all hold the same value. A blank description is stored as "none".
        item.Name = item.Name?.Trim();
        item.Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim();

        var entity = item.ToEntity();
        entity.CanvasX = item.Left;
        entity.CanvasY = item.Top;

        var result = await Store(entity);
        if (!result.Succeeded)
            return result;

        item.SceneId = entity.SceneId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return result;
    }

    public async Task<OperationResult> SavePosition(SceneDto item)
    {
        // A scene that has never been saved takes its place with it when it is.
        if (item.IsNew)
            return OperationResult.Success();

        var stored = await sceneRepository.GetItem(item.SceneId);
        if (stored is null)
            return OperationResult.Refused("The scene is no longer in the database.");

        // A copy, so the cached row is not changed if the database refuses.
        return await Store(new Scene
        {
            SceneId = stored.SceneId,
            DraftId = stored.DraftId,
            Name = stored.Name,
            Description = stored.Description,
            CanvasX = item.Left,
            CanvasY = item.Top,
            InsertTimestamp = stored.InsertTimestamp
        });
    }

    public async Task<OperationResult> DeleteScene(SceneDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        try
        {
            await DeleteHandingOnSource(item.SceneId);
            sceneRepository.ClearCache();

            // The database deleted the scene's arrows with it, the ones from characters and to chapters too.
            linkRepository.ClearCache();
            characterLinkRepository.ClearCache();
            chapterLinkRepository.ClearCache();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The scene couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private async Task DeleteHandingOnSource(int sceneId)
    {
        await using var context = contextFactory.CreateDbContextAsync(dbSettings.ConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();

        await CardSources.HandOnScene(context, sceneId);
        await context.Scenes.Where(x => x.SceneId == sceneId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    private async Task<OperationResult> Store(Scene entity)
    {
        try
        {
            await sceneRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the scene: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }
}

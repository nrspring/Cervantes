using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Scenes.Implementations;

public class SceneLinkService(ISceneRepository sceneRepository, ISceneLinkRepository linkRepository) : ISceneLinkService
{
    public async Task<List<SceneLinkDto>> GetLinks(int draftId)
    {
        var scenes = (await sceneRepository.GetAllItems()).Where(x => x.DraftId == draftId).Select(x => x.SceneId).ToHashSet();

        return (await linkRepository.GetAllItems())
            .Where(x => scenes.Contains(x.FromSceneId))
            .OrderBy(x => x.SceneLinkId)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(OperationResult Result, SceneLinkDto? Link)> Connect(
        int fromSceneId, int fromAnchor, int toSceneId, int toAnchor)
    {
        var scenes = await sceneRepository.GetAllItems();
        var from = scenes.FirstOrDefault(x => x.SceneId == fromSceneId);
        var to = scenes.FirstOrDefault(x => x.SceneId == toSceneId);

        if (from is null || to is null)
            return (OperationResult.Refused("One of the scenes is no longer in the database."), null);

        // The database cannot check this one by itself.
        if (from.DraftId != to.DraftId)
            return (OperationResult.Refused("An arrow joins two scenes of the same draft."), null);

        var stored = (await linkRepository.GetAllItems())
            .FirstOrDefault(x => x.FromSceneId == fromSceneId && x.ToSceneId == toSceneId);

        // A new object, so the cached row is not changed if the database refuses.
        var link = new SceneLink
        {
            SceneLinkId = stored?.SceneLinkId ?? 0,
            FromSceneId = fromSceneId,
            FromAnchor = fromAnchor,
            ToSceneId = toSceneId,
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

    public async Task<OperationResult> Delete(SceneLinkDto link)
    {
        try
        {
            await linkRepository.DeleteById(link.SceneLinkId);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The arrow couldn't be removed: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static SceneLinkDto ToDto(SceneLink x) => new(x.SceneLinkId, x.FromSceneId, x.FromAnchor, x.ToSceneId, x.ToAnchor);
}

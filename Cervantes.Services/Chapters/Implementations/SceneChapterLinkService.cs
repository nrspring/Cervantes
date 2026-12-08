using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Implementations;

public class SceneChapterLinkService(
    ISceneRepository sceneRepository,
    IChapterRepository chapterRepository,
    ISceneChapterLinkRepository linkRepository) : ISceneChapterLinkService
{
    public async Task<List<SceneChapterLinkDto>> GetLinks(int draftId)
    {
        var scenes = (await sceneRepository.GetAllItems()).Where(x => x.DraftId == draftId).Select(x => x.SceneId).ToHashSet();

        return (await linkRepository.GetAllItems())
            .Where(x => scenes.Contains(x.SceneId))
            .OrderBy(x => x.SceneChapterLinkId)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(OperationResult Result, SceneChapterLinkDto? Link)> Connect(
        int sceneId, int fromAnchor, int chapterId, int toAnchor)
    {
        var scene = (await sceneRepository.GetAllItems()).FirstOrDefault(x => x.SceneId == sceneId);
        var chapter = (await chapterRepository.GetAllItems()).FirstOrDefault(x => x.ChapterId == chapterId);

        if (scene is null || chapter is null)
            return (OperationResult.Refused("The scene or the chapter is no longer in the database."), null);

        // The database cannot check this one by itself.
        if (scene.DraftId != chapter.DraftId)
            return (OperationResult.Refused("An arrow joins a scene to a chapter of the same draft."), null);

        var stored = (await linkRepository.GetAllItems())
            .FirstOrDefault(x => x.SceneId == sceneId && x.ChapterId == chapterId);

        // A new object, so the cached row is not changed if the database refuses.
        var link = new SceneChapterLink
        {
            SceneChapterLinkId = stored?.SceneChapterLinkId ?? 0,
            SceneId = sceneId,
            FromAnchor = fromAnchor,
            ChapterId = chapterId,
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

    public async Task<OperationResult> Delete(int sceneChapterLinkId)
    {
        try
        {
            await linkRepository.DeleteById(sceneChapterLinkId);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The arrow couldn't be removed: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static SceneChapterLinkDto ToDto(SceneChapterLink x) =>
        new(x.SceneChapterLinkId, x.SceneId, x.FromAnchor, x.ChapterId, x.ToAnchor);
}

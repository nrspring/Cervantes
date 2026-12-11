using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Stories.Implementations;

public class StoryService(
    IStoryRepository storyRepository,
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
    INoteLinkRepository noteLinkRepository) : IStoryService
{
    public async Task<List<StoryDto>> GetStories(List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<StoryDto>();
        foreach (var story in (await storyRepository.GetAllItems()).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var dto = new StoryDto(updateSubscribers);
            await dto.InitializeFromEntity(story, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<StoryDto> CreateNew(List<ISendMessage> updateSubscribers)
    {
        var dto = new StoryDto(updateSubscribers);
        await dto.InitializeFromEntity(new Story
        {
            Name = string.Empty,
            Status = StoryStatusConstants.STATUS_IDEA
        }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(StoryDto item)
    {
        // What is stored is tidied, not the fields: this runs while the user pauses typing, and must not take away
        // the space they have just typed. A blank description is stored as "none".
        var entity = item.ToEntity();
        entity.Name = item.Name?.Trim() ?? string.Empty;
        entity.Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim();
        try
        {
            await storyRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the story: {(ex.InnerException ?? ex).Message}");
        }

        item.StoryId = entity.StoryId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteStory(StoryDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        try
        {
            await storyRepository.DeleteById(item.StoryId);

            // The database deleted the story's drafts and everything on them, so what is cached is out of date.
            draftRepository.ClearCache();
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
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The story couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }
}

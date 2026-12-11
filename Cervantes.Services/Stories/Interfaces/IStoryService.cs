using Cervantes.Mvvm.Interfaces;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Stories.Interfaces;

public interface IStoryService
{
    Task<List<StoryDto>> GetStories(List<ISendMessage> updateSubscribers);

    /// <summary>A blank story at the idea stage, not yet saved.</summary>
    Task<StoryDto> CreateNew(List<ISendMessage> updateSubscribers);

    Task<OperationResult> SaveItem(StoryDto item);

    Task<OperationResult> DeleteStory(StoryDto item);
}

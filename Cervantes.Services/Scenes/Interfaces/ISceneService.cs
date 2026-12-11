using Cervantes.Mvvm.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Scenes.Interfaces;

public interface ISceneService
{
    Task<List<SceneDto>> GetScenes(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>The saved scene's versions in the story's drafts, itself included, as draft id to scene id.</summary>
    Task<Dictionary<int, int>> GetVersions(int sceneId);

    /// <summary>A blank scene for the draft, not yet saved.</summary>
    Task<SceneDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>Stores everything about the scene, its place on the canvas included.</summary>
    Task<OperationResult> SaveItem(SceneDto item);

    /// <summary>Stores only where the card is, leaving unsaved changes to the name and description unsaved.</summary>
    Task<OperationResult> SavePosition(SceneDto item);

    Task<OperationResult> DeleteScene(SceneDto item);
}

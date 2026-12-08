using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Scenes.Interfaces;

public interface ISceneLinkService
{
    /// <summary>The arrows between the draft's scenes.</summary>
    Task<List<SceneLinkDto>> GetLinks(int draftId);

    /// <summary>
    /// Stores an arrow from one scene to another. If there already is one going that way, it is moved to these anchors
    /// instead. The arrow is returned when the database accepted it.
    /// </summary>
    Task<(OperationResult Result, SceneLinkDto? Link)> Connect(int fromSceneId, int fromAnchor, int toSceneId, int toAnchor);

    Task<OperationResult> Delete(SceneLinkDto link);
}

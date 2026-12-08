using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Interfaces;

public interface ISceneChapterLinkService
{
    /// <summary>The arrows from the draft's scenes to its chapters.</summary>
    Task<List<SceneChapterLinkDto>> GetLinks(int draftId);

    /// <summary>
    /// Stores an arrow from a scene to a chapter. If the two are already joined, the arrow is moved to these anchors
    /// instead. The arrow is returned when the database accepted it.
    /// </summary>
    Task<(OperationResult Result, SceneChapterLinkDto? Link)> Connect(int sceneId, int fromAnchor, int chapterId, int toAnchor);

    Task<OperationResult> Delete(int sceneChapterLinkId);
}

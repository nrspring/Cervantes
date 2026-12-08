using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Characters.Interfaces;

public interface ICharacterLinkService
{
    /// <summary>The arrows from the draft's characters to its scenes.</summary>
    Task<List<CharacterLinkDto>> GetLinks(int draftId);

    /// <summary>
    /// Stores an arrow from a character to a scene. If the two are already joined, the arrow is moved to these anchors
    /// instead. The arrow is returned when the database accepted it.
    /// </summary>
    Task<(OperationResult Result, CharacterLinkDto? Link)> Connect(int characterId, int fromAnchor, int sceneId, int toAnchor);

    Task<OperationResult> Delete(int characterLinkId);
}

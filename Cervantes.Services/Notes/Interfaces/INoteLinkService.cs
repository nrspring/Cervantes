using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Notes.Interfaces;

public interface INoteLinkService
{
    /// <summary>The arrows from the draft's notes to what they are attached to.</summary>
    Task<List<NoteLinkDto>> GetLinks(int draftId);

    /// <summary>
    /// Stores an arrow from a note to a scene, character or chapter. If the two are already joined, the arrow is moved
    /// to these anchors instead. The arrow is returned when the database accepted it.
    /// </summary>
    Task<(OperationResult Result, NoteLinkDto? Link)> Connect(
        int noteId, int fromAnchor, NoteTarget target, int targetId, int toAnchor);

    Task<OperationResult> Delete(int noteLinkId);
}

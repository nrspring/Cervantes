using Cervantes.Services.StartNodes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.StartNodes.Interfaces;

/// <summary>The Start card of each draft, and the arrow from it to the first chapter.</summary>
public interface IStartNodeService
{
    /// <summary>Null if the draft has no Start card yet.</summary>
    Task<StartNodeDto?> Get(int draftId);

    /// <summary>
    /// The draft's Start card, put at the given place if it has none yet. Null if it could not be stored.
    /// </summary>
    Task<StartNodeDto?> Place(int draftId, double left, double top);

    Task<OperationResult> SavePosition(int draftId, double left, double top);

    /// <summary>Draws the arrow to a chapter of the same draft, in place of any there was.</summary>
    Task<OperationResult> Connect(int draftId, int fromAnchor, int chapterId, int toAnchor);

    Task<OperationResult> Disconnect(int draftId);

    /// <summary>
    /// Draws the arrow to a chapter just stored for the first time, if it is the only one its draft has. Which sides
    /// of the two cards it joins follows from where the chapter's card is.
    /// </summary>
    Task ConnectFirstChapter(int draftId, int chapterId, double chapterLeft, double chapterTop);
}

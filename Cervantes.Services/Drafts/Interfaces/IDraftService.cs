using NRS.Mvvm.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Drafts.Interfaces;

public interface IDraftService
{
    /// <summary>
    /// The saved story's drafts, oldest first. A story with none, which is one just saved for the first time, is given
    /// its first. The list is empty only if that could not be stored.
    /// </summary>
    Task<List<DraftDto>> GetDrafts(int storyId, List<ISendMessage> updateSubscribers);

    /// <summary>A draft with a suggested name, not yet saved.</summary>
    Task<DraftDto> CreateNew(int storyId, int existingDrafts, List<ISendMessage> updateSubscribers);

    /// <summary>
    /// Stores the draft. For a new one, <paramref name="copyScenesFromDraftId"/> names a draft whose saved scenes it
    /// starts with: the draft and the copies are stored together or not at all.
    /// </summary>
    Task<OperationResult> SaveItem(DraftDto item, int? copyScenesFromDraftId = null);

    /// <summary>Deletes the draft and its scenes. Refused for a story's only draft.</summary>
    Task<OperationResult> DeleteDraft(DraftDto item);
}

using Cervantes.Mvvm.Interfaces;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Notes.Interfaces;

public interface INoteService
{
    Task<List<NoteDto>> GetNotes(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>A blank note for the draft, not yet saved.</summary>
    Task<NoteDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>Stores everything about the note, its place on the canvas included.</summary>
    Task<OperationResult> SaveItem(NoteDto item);

    /// <summary>Stores only where the card is, leaving unsaved changes to the name and text unsaved.</summary>
    Task<OperationResult> SavePosition(NoteDto item);

    Task<OperationResult> DeleteNote(NoteDto item);
}

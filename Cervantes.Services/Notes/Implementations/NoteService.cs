using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Notes.Implementations;

public class NoteService(INoteRepository noteRepository, INoteLinkRepository linkRepository) : INoteService
{
    public async Task<List<NoteDto>> GetNotes(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<NoteDto>();
        foreach (var note in (await noteRepository.GetAllItems()).Where(x => x.DraftId == draftId).OrderBy(x => x.NoteId))
        {
            var dto = new NoteDto(updateSubscribers) { Left = note.CanvasX, Top = note.CanvasY };
            await dto.InitializeFromEntity(note, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<NoteDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dto = new NoteDto(updateSubscribers);
        await dto.InitializeFromEntity(new Note { DraftId = draftId, Name = string.Empty }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(NoteDto item)
    {
        // What is stored is tidied, not the fields: this runs while the user pauses typing, and must not take away
        // the space or new line they have just typed. Blank text is stored as "none".
        var entity = item.ToEntity();
        entity.Name = item.Name?.Trim() ?? string.Empty;
        entity.Text = string.IsNullOrWhiteSpace(item.Text) ? null : item.Text.TrimEnd();
        entity.CanvasX = item.Left;
        entity.CanvasY = item.Top;

        var result = await Store(entity);
        if (!result.Succeeded)
            return result;

        item.NoteId = entity.NoteId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return result;
    }

    public async Task<OperationResult> SavePosition(NoteDto item)
    {
        // A note that has never been saved takes its place with it when it is.
        if (item.IsNew)
            return OperationResult.Success();

        var stored = await noteRepository.GetItem(item.NoteId);
        if (stored is null)
            return OperationResult.Refused("The note is no longer in the database.");

        // A copy, so the cached row is not changed if the database refuses.
        return await Store(new Note
        {
            NoteId = stored.NoteId,
            DraftId = stored.DraftId,
            Name = stored.Name,
            Text = stored.Text,
            CanvasX = item.Left,
            CanvasY = item.Top,
            InsertTimestamp = stored.InsertTimestamp
        });
    }

    public async Task<OperationResult> DeleteNote(NoteDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        try
        {
            await noteRepository.DeleteById(item.NoteId);

            // The database deleted the note's arrows with it.
            linkRepository.ClearCache();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The note couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private async Task<OperationResult> Store(Note entity)
    {
        try
        {
            await noteRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the note: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }
}

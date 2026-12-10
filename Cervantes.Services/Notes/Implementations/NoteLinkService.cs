using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Notes.Implementations;

public class NoteLinkService(
    INoteRepository noteRepository,
    ISceneRepository sceneRepository,
    ICharacterRepository characterRepository,
    IChapterRepository chapterRepository,
    INoteLinkRepository linkRepository) : INoteLinkService
{
    public async Task<List<NoteLinkDto>> GetLinks(int draftId)
    {
        var notes = (await noteRepository.GetAllItems()).Where(x => x.DraftId == draftId).Select(x => x.NoteId).ToHashSet();

        return (await linkRepository.GetAllItems())
            .Where(x => notes.Contains(x.NoteId))
            .OrderBy(x => x.NoteLinkId)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(OperationResult Result, NoteLinkDto? Link)> Connect(
        int noteId, int fromAnchor, NoteTarget target, int targetId, int toAnchor)
    {
        var note = (await noteRepository.GetAllItems()).FirstOrDefault(x => x.NoteId == noteId);
        var targetDraftId = await DraftOf(target, targetId);

        if (note is null || targetDraftId is null)
            return (OperationResult.Refused("The note or what it is attached to is no longer in the database."), null);

        // The database cannot check this one by itself.
        if (note.DraftId != targetDraftId)
            return (OperationResult.Refused("An arrow joins a note to something in the same draft."), null);

        var stored = (await linkRepository.GetAllItems())
            .FirstOrDefault(x => x.NoteId == noteId && TargetOf(x) == (target, targetId));

        // A new object, so the cached row is not changed if the database refuses.
        var link = new NoteLink
        {
            NoteLinkId = stored?.NoteLinkId ?? 0,
            NoteId = noteId,
            FromAnchor = fromAnchor,
            SceneId = target == NoteTarget.Scene ? targetId : null,
            CharacterId = target == NoteTarget.Character ? targetId : null,
            ChapterId = target == NoteTarget.Chapter ? targetId : null,
            ToAnchor = toAnchor,
            InsertTimestamp = stored?.InsertTimestamp ?? default
        };

        try
        {
            await linkRepository.InsertOrUpdate(link);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return (OperationResult.Refused($"The database refused the arrow: {(ex.InnerException ?? ex).Message}"), null);
        }

        return (OperationResult.Success(), ToDto(link));
    }

    public async Task<OperationResult> Delete(int noteLinkId)
    {
        try
        {
            await linkRepository.DeleteById(noteLinkId);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The arrow couldn't be removed: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private async Task<int?> DraftOf(NoteTarget target, int id) => target switch
    {
        NoteTarget.Scene => (await sceneRepository.GetAllItems()).FirstOrDefault(x => x.SceneId == id)?.DraftId,
        NoteTarget.Character => (await characterRepository.GetAllItems()).FirstOrDefault(x => x.CharacterId == id)?.DraftId,
        _ => (await chapterRepository.GetAllItems()).FirstOrDefault(x => x.ChapterId == id)?.DraftId
    };

    private static (NoteTarget Target, int Id) TargetOf(NoteLink x) =>
        x.SceneId is { } scene ? (NoteTarget.Scene, scene)
        : x.CharacterId is { } character ? (NoteTarget.Character, character)
        : (NoteTarget.Chapter, x.ChapterId ?? 0);

    private static NoteLinkDto ToDto(NoteLink x)
    {
        var (target, id) = TargetOf(x);
        return new NoteLinkDto(x.NoteLinkId, x.NoteId, x.FromAnchor, target, id, x.ToAnchor);
    }
}

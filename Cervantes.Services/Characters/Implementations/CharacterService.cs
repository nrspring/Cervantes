using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Data.Entities;
using Cervantes.Data.Implementations;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Characters.Implementations;

public class CharacterService(
    ICharacterRepository characterRepository,
    ICharacterLinkRepository linkRepository,
    INoteLinkRepository noteLinkRepository,
    INrsDbContextFactory<CervantesContext> contextFactory,
    IDbSettings dbSettings) : ICharacterService
{
    public async Task<List<CharacterDto>> GetCharacters(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dtos = new List<CharacterDto>();
        foreach (var character in (await characterRepository.GetAllItems()).Where(x => x.DraftId == draftId).OrderBy(x => x.CharacterId))
        {
            var dto = new CharacterDto(updateSubscribers) { Left = character.CanvasX, Top = character.CanvasY };
            await dto.InitializeFromEntity(character, false);
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<Dictionary<int, int>> GetVersions(int characterId) => CardSources.Versions(
        (await characterRepository.GetAllItems()).Select(x => (x.CharacterId, x.SourceCharacterId, x.DraftId)), characterId);

    public async Task<CharacterDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers)
    {
        var dto = new CharacterDto(updateSubscribers);
        await dto.InitializeFromEntity(new Character { DraftId = draftId, Name = string.Empty }, true);
        return dto;
    }

    public async Task<OperationResult> SaveItem(CharacterDto item)
    {
        // What is stored is tidied, not the fields: this runs while the user pauses typing, and must not take away
        // the space they have just typed. A blank field is stored as "none".
        var entity = item.ToEntity();
        entity.Name = item.Name?.Trim() ?? string.Empty;
        entity.PhysicalDescription = NoneIfBlank(item.PhysicalDescription);
        entity.SpeakingStyle = NoneIfBlank(item.SpeakingStyle);
        entity.Mannerisms = NoneIfBlank(item.Mannerisms);
        entity.Arc = NoneIfBlank(item.Arc);
        entity.Miscellaneous = NoneIfBlank(item.Miscellaneous);
        entity.CanvasX = item.Left;
        entity.CanvasY = item.Top;

        var result = await Store(entity);
        if (!result.Succeeded)
            return result;

        item.CharacterId = entity.CharacterId;
        item.InsertTimestamp = entity.InsertTimestamp;
        item.UpdateTimestamp = entity.UpdateTimestamp;
        item.IsNew = false;
        await item.SetOriginalEntity();
        return result;
    }

    public async Task<OperationResult> SavePosition(CharacterDto item)
    {
        // A character that has never been saved takes its place with it when it is.
        if (item.IsNew)
            return OperationResult.Success();

        var stored = await characterRepository.GetItem(item.CharacterId);
        if (stored is null)
            return OperationResult.Refused("The character is no longer in the database.");

        // A copy, so the cached row is not changed if the database refuses.
        return await Store(new Character
        {
            CharacterId = stored.CharacterId,
            DraftId = stored.DraftId,
            Name = stored.Name,
            PhysicalDescription = stored.PhysicalDescription,
            SpeakingStyle = stored.SpeakingStyle,
            Mannerisms = stored.Mannerisms,
            Arc = stored.Arc,
            Miscellaneous = stored.Miscellaneous,
            CanvasX = item.Left,
            CanvasY = item.Top,
            InsertTimestamp = stored.InsertTimestamp
        });
    }

    public async Task<OperationResult> DeleteCharacter(CharacterDto item)
    {
        if (item.IsNew)
            return OperationResult.Success();

        try
        {
            await DeleteHandingOnSource(item.CharacterId);
            characterRepository.ClearCache();

            // The database deleted the character's arrows with it, the notes' too.
            linkRepository.ClearCache();
            noteLinkRepository.ClearCache();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The character couldn't be deleted: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static string? NoneIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private async Task DeleteHandingOnSource(int characterId)
    {
        await using var context = contextFactory.CreateDbContextAsync(dbSettings.ConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();

        await CardSources.HandOnCharacter(context, characterId);
        await context.Characters.Where(x => x.CharacterId == characterId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    private async Task<OperationResult> Store(Character entity)
    {
        try
        {
            await characterRepository.InsertOrUpdate(entity);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the character: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }
}

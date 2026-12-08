using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Characters.Implementations;

public class CharacterLinkService(
    ICharacterRepository characterRepository,
    ISceneRepository sceneRepository,
    ICharacterLinkRepository linkRepository) : ICharacterLinkService
{
    public async Task<List<CharacterLinkDto>> GetLinks(int draftId)
    {
        var characters = (await characterRepository.GetAllItems())
            .Where(x => x.DraftId == draftId)
            .Select(x => x.CharacterId)
            .ToHashSet();

        return (await linkRepository.GetAllItems())
            .Where(x => characters.Contains(x.CharacterId))
            .OrderBy(x => x.CharacterLinkId)
            .Select(ToDto)
            .ToList();
    }

    public async Task<(OperationResult Result, CharacterLinkDto? Link)> Connect(
        int characterId, int fromAnchor, int sceneId, int toAnchor)
    {
        var character = (await characterRepository.GetAllItems()).FirstOrDefault(x => x.CharacterId == characterId);
        var scene = (await sceneRepository.GetAllItems()).FirstOrDefault(x => x.SceneId == sceneId);

        if (character is null || scene is null)
            return (OperationResult.Refused("The character or the scene is no longer in the database."), null);

        // The database cannot check this one by itself.
        if (character.DraftId != scene.DraftId)
            return (OperationResult.Refused("An arrow joins a character to a scene of the same draft."), null);

        var stored = (await linkRepository.GetAllItems())
            .FirstOrDefault(x => x.CharacterId == characterId && x.SceneId == sceneId);

        // A new object, so the cached row is not changed if the database refuses.
        var link = new CharacterLink
        {
            CharacterLinkId = stored?.CharacterLinkId ?? 0,
            CharacterId = characterId,
            FromAnchor = fromAnchor,
            SceneId = sceneId,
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

    public async Task<OperationResult> Delete(int characterLinkId)
    {
        try
        {
            await linkRepository.DeleteById(characterLinkId);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The arrow couldn't be removed: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static CharacterLinkDto ToDto(CharacterLink x) =>
        new(x.CharacterLinkId, x.CharacterId, x.FromAnchor, x.SceneId, x.ToAnchor);
}

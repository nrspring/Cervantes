using Cervantes.Mvvm.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Services.Characters.Interfaces;

public interface ICharacterService
{
    Task<List<CharacterDto>> GetCharacters(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>The saved character's versions in the story's drafts, itself included, as draft id to character id.</summary>
    Task<Dictionary<int, int>> GetVersions(int characterId);

    /// <summary>A blank character for the draft, not yet saved.</summary>
    Task<CharacterDto> CreateNew(int draftId, List<ISendMessage> updateSubscribers);

    /// <summary>Stores everything about the character, its place on the canvas included.</summary>
    Task<OperationResult> SaveItem(CharacterDto item);

    /// <summary>Stores only where the card is, leaving unsaved changes to what is written unsaved.</summary>
    Task<OperationResult> SavePosition(CharacterDto item);

    Task<OperationResult> DeleteCharacter(CharacterDto item);
}

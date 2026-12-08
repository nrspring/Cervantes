using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Implementations;

namespace Cervantes.Services.Support;

/// <summary>
/// The record of which card each was copied from. It is what tells that cards in different drafts are versions of one
/// another, and it is kept up when a card is about to be deleted: whatever was copied from it takes its source
/// instead, so with the middle one of three drafts gone, the third still points back to the first. A deleted card with
/// no source passes its place to the oldest of its copies. Hand on inside the transaction that does the deleting.
/// </summary>
internal static class CardSources
{
    /// <summary>
    /// The versions of one card, as draft id to card id: every card that leads back by its sources to the same first
    /// one, itself included. Empty if the card is not among them.
    /// </summary>
    public static Dictionary<int, int> Versions(IEnumerable<(int Id, int? Source, int DraftId)> cards, int of)
    {
        var all = cards.ToDictionary(x => x.Id);
        if (!all.ContainsKey(of))
            return [];

        int First(int id)
        {
            while (all[id].Source is { } source && all.ContainsKey(source))
                id = source;
            return id;
        }

        var first = First(of);
        return all.Values
            .Where(x => First(x.Id) == first)
            .GroupBy(x => x.DraftId)
            .ToDictionary(x => x.Key, x => x.Any(card => card.Id == of) ? of : x.Min(card => card.Id));
    }

    public static async Task HandOnScene(CervantesContext context, int sceneId)
    {
        var source = await context.Scenes.Where(x => x.SceneId == sceneId).Select(x => x.SourceSceneId).FirstOrDefaultAsync();
        var heir = source is null
            ? await context.Scenes.Where(x => x.SourceSceneId == sceneId).MinAsync(x => (int?)x.SceneId)
            : null;
        await context.Scenes.Where(x => x.SourceSceneId == sceneId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceSceneId, x => x.SceneId == heir ? null : source ?? heir));
    }

    public static async Task HandOnCharacter(CervantesContext context, int characterId)
    {
        var source = await context.Characters.Where(x => x.CharacterId == characterId).Select(x => x.SourceCharacterId).FirstOrDefaultAsync();
        var heir = source is null
            ? await context.Characters.Where(x => x.SourceCharacterId == characterId).MinAsync(x => (int?)x.CharacterId)
            : null;
        await context.Characters.Where(x => x.SourceCharacterId == characterId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceCharacterId, x => x.CharacterId == heir ? null : source ?? heir));
    }

    public static async Task HandOnChapter(CervantesContext context, int chapterId)
    {
        var source = await context.Chapters.Where(x => x.ChapterId == chapterId).Select(x => x.SourceChapterId).FirstOrDefaultAsync();
        var heir = source is null
            ? await context.Chapters.Where(x => x.SourceChapterId == chapterId).MinAsync(x => (int?)x.ChapterId)
            : null;
        await context.Chapters.Where(x => x.SourceChapterId == chapterId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceChapterId, x => x.ChapterId == heir ? null : source ?? heir));
    }
}

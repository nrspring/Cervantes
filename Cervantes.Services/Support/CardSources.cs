using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Implementations;

namespace Cervantes.Services.Support;

/// <summary>
/// Keeps copies' sources on record when a card is about to be deleted: whatever was copied from it takes its source
/// instead. So with the middle one of three drafts gone, the third still points back to the first. Call inside the
/// transaction that does the deleting.
/// </summary>
internal static class CardSources
{
    public static async Task HandOnScene(CervantesContext context, int sceneId)
    {
        var source = await context.Scenes.Where(x => x.SceneId == sceneId).Select(x => x.SourceSceneId).FirstOrDefaultAsync();
        await context.Scenes.Where(x => x.SourceSceneId == sceneId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceSceneId, source));
    }

    public static async Task HandOnCharacter(CervantesContext context, int characterId)
    {
        var source = await context.Characters.Where(x => x.CharacterId == characterId).Select(x => x.SourceCharacterId).FirstOrDefaultAsync();
        await context.Characters.Where(x => x.SourceCharacterId == characterId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceCharacterId, source));
    }

    public static async Task HandOnChapter(CervantesContext context, int chapterId)
    {
        var source = await context.Chapters.Where(x => x.ChapterId == chapterId).Select(x => x.SourceChapterId).FirstOrDefaultAsync();
        await context.Chapters.Where(x => x.SourceChapterId == chapterId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SourceChapterId, source));
    }
}

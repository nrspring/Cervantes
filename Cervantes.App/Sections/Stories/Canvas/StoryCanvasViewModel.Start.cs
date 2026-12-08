using Cervantes.Services.Chapters.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>The Start card of each draft, and its arrow.</summary>
public partial class StoryCanvasViewModel
{
    // Put on a board as it is first shown. A draft that is only looked back at goes without.
    private async Task AddStart(DraftBoard board, int draftId)
    {
        var (left, top) = FreePlace(board.Cards);
        if (await startNodeService.Place(draftId, left, top) is not { } node)
            return;

        var start = new StartCard(draftId) { Left = node.CanvasX, Top = node.CanvasY };
        board.Cards.Insert(0, start);

        if (board.Chapters.FirstOrDefault(x => x.ChapterId == node.ChapterId) is { } chapter)
            board.Arrows.Add(new ArrowViewModel(draftId, start, node.FromAnchor, chapter, node.ToAnchor));
    }

    // Saving a draft's first chapter draws the arrow to it; this puts it on the canvas.
    private async Task ShowStartArrow(ChapterDto chapter)
    {
        var board = _boards.Values.FirstOrDefault(x => x.Chapters.Contains(chapter));
        if (board?.Cards.OfType<StartCard>().FirstOrDefault() is not { } start)
            return;

        var node = await startNodeService.Get(start.DraftId);
        if (node?.ChapterId != chapter.ChapterId || board.Arrows.Any(x => x.From == start))
            return;

        board.Arrows.Add(new ArrowViewModel(start.DraftId, start, node.FromAnchor, chapter, node.ToAnchor));
        Arrange();
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Interfaces;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.StartNodes.Dto;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.StartNodes.Implementations;

public class StartNodeService(IStartNodeRepository startNodeRepository, IChapterRepository chapterRepository)
    : IStartNodeService
{
    // The middle anchor of each side.
    private const int TOP = 0 * AnchorConstants.PER_SIDE + 1;
    private const int RIGHT = 1 * AnchorConstants.PER_SIDE + 1;
    private const int BOTTOM = 2 * AnchorConstants.PER_SIDE + 1;
    private const int LEFT = 3 * AnchorConstants.PER_SIDE + 1;

    // Cards nearer than this in height are side by side.
    private const double ROW = 70;

    public async Task<StartNodeDto?> Get(int draftId) => await Stored(draftId) is { } node ? ToDto(node) : null;

    public async Task<StartNodeDto?> Place(int draftId, double left, double top)
    {
        if (await Stored(draftId) is { } existing)
            return ToDto(existing);

        var node = new StartNode { DraftId = draftId, CanvasX = left, CanvasY = top };
        return (await Store(node)).Succeeded ? ToDto(node) : null;
    }

    public async Task<OperationResult> SavePosition(int draftId, double left, double top)
    {
        if (await Copy(draftId) is not { } node)
            return OperationResult.Refused("The Start card is no longer in the database.");

        node.CanvasX = left;
        node.CanvasY = top;
        return await Store(node);
    }

    public async Task<OperationResult> Connect(int draftId, int fromAnchor, int chapterId, int toAnchor)
    {
        // The database cannot check this one by itself.
        if ((await chapterRepository.GetAllItems()).FirstOrDefault(x => x.ChapterId == chapterId)?.DraftId != draftId)
            return OperationResult.Refused("The Start arrow goes to a chapter of the same draft.");

        if (await Copy(draftId) is not { } node)
            return OperationResult.Refused("The Start card is no longer in the database.");

        node.ChapterId = chapterId;
        node.FromAnchor = fromAnchor;
        node.ToAnchor = toAnchor;
        return await Store(node);
    }

    public async Task<OperationResult> Disconnect(int draftId)
    {
        if (await Copy(draftId) is not { } node)
            return OperationResult.Success();

        node.ChapterId = null;
        node.FromAnchor = 0;
        node.ToAnchor = 0;
        return await Store(node);
    }

    public async Task ConnectFirstChapter(int draftId, int chapterId, double chapterLeft, double chapterTop)
    {
        var node = await Stored(draftId);
        if (node is null || node.ChapterId is not null
            || (await chapterRepository.GetAllItems()).Any(x => x.DraftId == draftId && x.ChapterId != chapterId))
            return;

        var (right, down) = (chapterLeft - node.CanvasX, chapterTop - node.CanvasY);
        var (from, to) = Math.Abs(down) < ROW
            ? right >= 0 ? (RIGHT, LEFT) : (LEFT, RIGHT)
            : down > 0 ? (BOTTOM, TOP) : (TOP, BOTTOM);

        // Without the arrow the chapter is still saved, and the user can draw it.
        await Connect(draftId, from, chapterId, to);
    }

    private async Task<StartNode?> Stored(int draftId) =>
        (await startNodeRepository.GetAllItems()).FirstOrDefault(x => x.DraftId == draftId);

    // A new object, so the cached row is not changed if the database refuses.
    private async Task<StartNode?> Copy(int draftId) => await Stored(draftId) is not { } node
        ? null
        : new StartNode
        {
            StartNodeId = node.StartNodeId,
            DraftId = node.DraftId,
            CanvasX = node.CanvasX,
            CanvasY = node.CanvasY,
            ChapterId = node.ChapterId,
            FromAnchor = node.FromAnchor,
            ToAnchor = node.ToAnchor,
            InsertTimestamp = node.InsertTimestamp
        };

    private async Task<OperationResult> Store(StartNode node)
    {
        try
        {
            await startNodeRepository.InsertOrUpdate(node);
        }
        catch (Exception ex) when (ex is DbUpdateException or SqliteException)
        {
            return OperationResult.Refused($"The database refused the Start card: {(ex.InnerException ?? ex).Message}");
        }

        return OperationResult.Success();
    }

    private static StartNodeDto ToDto(StartNode x) =>
        new(x.DraftId, x.CanvasX, x.CanvasY, x.ChapterId, x.FromAnchor, x.ToAnchor);
}

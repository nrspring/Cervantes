using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Chapters;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The chapters that the arrows from Start do not arrive at, and so a PDF of the draft would leave out. A card with
/// nothing on it yet is nothing to miss, as when the book is put together.
/// </summary>
public partial class StoryCanvasViewModel
{
    // A popup under the pointer cannot be scrolled.
    private const int OFF_PATH_LISTED = 10;

    /// <summary>As they lie on the canvas, from the top.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOffPath), nameof(OffPathBadge), nameof(OffPathCount), nameof(OffPathListed),
        nameof(OffPathMore))]
    private IReadOnlyList<ChapterDto> offPath = [];

    /// <summary>What would bring them in.</summary>
    [ObservableProperty]
    private string? offPathHint;

    public bool HasOffPath => OffPath.Count > 0;

    public string OffPathBadge => $"{OffPath.Count} not in PDF";

    public string OffPathCount => OffPath.Count == 1 ? "1 chapter" : $"{OffPath.Count} chapters";

    public IEnumerable<ChapterDto> OffPathListed => OffPath.Take(OFF_PATH_LISTED);

    public string? OffPathMore => OffPath.Count > OFF_PATH_LISTED ? $"and {OffPath.Count - OFF_PATH_LISTED} more" : null;

    private void FindOffPath()
    {
        if (ShownBoard is not { } board)
        {
            OffPath = [];
            return;
        }

        var first = board.Arrows.FirstOrDefault(x => x.From is StartCard)?.To;
        var reached = first is null
            ? new HashSet<ICanvasCard>()
            : ChapterPaths.Reached(ChapterArrows().Select(x => (x.From, x.To)).ToList(), first);

        OffPathHint = first is null
            ? "Start isn't joined to a chapter yet. Draw an arrow from it to the first one."
            : "The PDF follows the arrows from Start. Join these to that path to include them.";
        OffPath = board.Chapters.Where(x => !x.IsBlank && !reached.Contains(x))
            .OrderBy(x => x.Top).ThenBy(x => x.Left)
            .ToList();
    }
}

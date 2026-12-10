using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The card that says where a draft's story begins. There is one on every canvas: it can be moved and an arrow drawn
/// from it to a chapter, but it is not opened, renamed or deleted.
/// </summary>
public partial class StartCard(int draftId) : ObservableObject, ICanvasCard
{
    public int DraftId => draftId;
    public string? Name => "Start";

    [ObservableProperty]
    private double left;
    [ObservableProperty]
    private double top;
    [ObservableProperty]
    private double width = ICanvasCard.MIN_WIDTH;
    [ObservableProperty]
    private double height = ICanvasCard.MIN_HEIGHT;

    /// <summary>It is stored from the start, so an arrow can always be drawn from it.</summary>
    public bool IsNew => false;
}

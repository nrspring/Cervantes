using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>A stored arrow as drawn on the canvas. It follows its two cards as they are moved.</summary>
public partial class ArrowViewModel : ObservableObject
{
    /// <summary>Half the width of the button that removes a selected arrow.</summary>
    private const double BUTTON_HALF = 12;

    private readonly int _fromAnchor;
    private readonly int _toAnchor;

    public ArrowViewModel(int linkId, ICanvasCard from, int fromAnchor, ICanvasCard to, int toAnchor)
    {
        LinkId = linkId;
        From = from;
        To = to;
        _fromAnchor = fromAnchor;
        _toAnchor = toAnchor;
        shape = Draw();

        From.PropertyChanged += OnEndChanged;
        To.PropertyChanged += OnEndChanged;
    }

    /// <summary>The stored row's id. Which table it is in follows from the kinds of card at the two ends.</summary>
    public int LinkId { get; }

    public ICanvasCard From { get; }
    public ICanvasCard To { get; }

    /// <summary>It shows who is in a scene, not which scene follows which, and is drawn in the characters' colour.</summary>
    public bool IsFromCharacter => From is CharacterDto;

    /// <summary>It attaches a note to something, and is drawn dashed in the notes' colour.</summary>
    public bool IsFromNote => From is NoteDto;

    /// <summary>It shows which chapter a scene is in, or which chapter follows which, and takes the chapters' colour.</summary>
    public bool IsToChapter => To is ChapterDto;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveLeft), nameof(RemoveTop))]
    private ArrowShape shape;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>What is wrong with it, for an arrow between chapters that breaks the rules; null for every other.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    private string? warning;

    public bool HasWarning => Warning is not null;

    public double RemoveLeft => Shape.Middle.X - BUTTON_HALF;
    public double RemoveTop => Shape.Middle.Y - BUTTON_HALF;

    /// <summary>Stops following the cards, once the arrow is gone.</summary>
    public void Detach()
    {
        From.PropertyChanged -= OnEndChanged;
        To.PropertyChanged -= OnEndChanged;
    }

    private void OnEndChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ICanvasCard.Left) or nameof(ICanvasCard.Top) or nameof(ICanvasCard.Width)
            or nameof(ICanvasCard.Height))
            Shape = Draw();
    }

    private ArrowShape Draw() => ArrowGeometry.Between(
        ArrowGeometry.Anchor(From, _fromAnchor),
        ArrowGeometry.Outward(_fromAnchor),
        ArrowGeometry.Anchor(To, _toAnchor),
        ArrowGeometry.Outward(_toAnchor));
}

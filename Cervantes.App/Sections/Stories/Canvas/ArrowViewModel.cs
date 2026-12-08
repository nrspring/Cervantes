using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Scenes.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>A stored arrow as drawn on the canvas. It follows its two cards as they are moved.</summary>
public partial class ArrowViewModel : ObservableObject
{
    /// <summary>Half the width of the button that removes a selected arrow.</summary>
    private const double BUTTON_HALF = 12;

    public ArrowViewModel(SceneLinkDto link, SceneDto from, SceneDto to)
    {
        Link = link;
        From = from;
        To = to;
        shape = Draw();

        From.PropertyChanged += OnEndChanged;
        To.PropertyChanged += OnEndChanged;
    }

    public SceneLinkDto Link { get; }
    public SceneDto From { get; }
    public SceneDto To { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveLeft), nameof(RemoveTop))]
    private ArrowShape shape;

    [ObservableProperty]
    private bool isSelected;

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
        if (e.PropertyName is nameof(SceneDto.Left) or nameof(SceneDto.Top))
            Shape = Draw();
    }

    private ArrowShape Draw() => ArrowGeometry.Between(
        ArrowGeometry.Anchor(From.Left, From.Top, Link.FromAnchor),
        ArrowGeometry.Outward(Link.FromAnchor),
        ArrowGeometry.Anchor(To.Left, To.Top, Link.ToAnchor),
        ArrowGeometry.Outward(Link.ToAnchor));
}

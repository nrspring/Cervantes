using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;
using Cervantes.Services.Support;

namespace Cervantes.Services.Scenes.Dto;

public partial class SceneDto(List<ISendMessage> updateSubscribers)
    : DtoBase<SceneDto, Scene>(updateSubscribers), ICanvasCard
{
    [ObservableProperty]
    private int sceneId;
    [ObservableProperty]
    private int draftId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    private string? description;
    [ObservableProperty]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    // The card's place on the canvas. Deliberately not named after Scene.CanvasX/CanvasY: DtoBase matches by name, and
    // moving a card is stored at once, so it is not an unsaved change and Discard must not move the card back.
    [ObservableProperty]
    private double left;
    [ObservableProperty]
    private double top;

    // How big the card is as shown: it grows to hold its whole name. Not stored.
    [ObservableProperty]
    private double width = ICanvasCard.MIN_WIDTH;
    [ObservableProperty]
    private double height = ICanvasCard.MIN_HEIGHT;

    /// <summary>What the card shows.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(new scene)" : Name;

    /// <summary>Nothing has been typed into it.</summary>
    public bool IsBlank => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Description);

    protected override Task<List<ValidationItemViewModel>> ImplementValidate()
    {
        var errors = new List<ValidationItemViewModel>();

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add(new(nameof(Name), "Name is required."));
        else if (Name.IndexOfAny(['\t', '\r', '\n']) >= 0)
            errors.Add(new(nameof(Name), "Name cannot contain tabs or line breaks."));

        return Task.FromResult(errors);
    }
}

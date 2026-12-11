using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;
using Cervantes.Services.Support;

namespace Cervantes.Services.Characters.Dto;

public partial class CharacterDto(List<ISendMessage> updateSubscribers)
    : DtoBase<CharacterDto, Character>(updateSubscribers), ICanvasCard
{
    [ObservableProperty]
    private int characterId;
    [ObservableProperty]
    private int draftId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    private string? physicalDescription;
    [ObservableProperty]
    private string? speakingStyle;
    [ObservableProperty]
    private string? mannerisms;
    [ObservableProperty]
    private string? arc;
    [ObservableProperty]
    private string? miscellaneous;
    [ObservableProperty]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    // The card's place on the canvas. Deliberately not named after Character.CanvasX/CanvasY, as for SceneDto: moving
    // a card is stored at once, so it is not an unsaved change and Discard must not move the card back.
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
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(new character)" : Name;

    /// <summary>Nothing has been typed into it.</summary>
    public bool IsBlank => string.IsNullOrWhiteSpace(Name)
        && string.IsNullOrWhiteSpace(PhysicalDescription)
        && string.IsNullOrWhiteSpace(SpeakingStyle)
        && string.IsNullOrWhiteSpace(Mannerisms)
        && string.IsNullOrWhiteSpace(Arc)
        && string.IsNullOrWhiteSpace(Miscellaneous);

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

using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;
using Cervantes.Services.Support;

namespace Cervantes.Services.Notes.Dto;

public partial class NoteDto(List<ISendMessage> updateSubscribers)
    : DtoBase<NoteDto, Note>(updateSubscribers), ICanvasCard
{
    // Enough to fill a card's one line.
    private const int EXCERPT_LENGTH = 100;

    [ObservableProperty]
    private int noteId;
    [ObservableProperty]
    private int draftId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Excerpt))]
    private string? text;
    [ObservableProperty]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    // The card's place on the canvas. Deliberately not named after Note.CanvasX/CanvasY, as for SceneDto: moving a card
    // is stored at once, so it is not an unsaved change and Discard must not move the card back.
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
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(new note)" : Name;

    /// <summary>How the text begins, on one line, for the card.</summary>
    public string Excerpt
    {
        get
        {
            var start = Text.AsSpan().TrimStart();
            if (start.Length > EXCERPT_LENGTH)
                start = start[..EXCERPT_LENGTH];

            return string.Join(' ', start.ToString().Split(['\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
        }
    }

    /// <summary>Nothing has been typed into it.</summary>
    public bool IsBlank => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Text);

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

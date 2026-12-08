using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.LookBack;

/// <summary>One draft in the row at the top of a card's window.</summary>
/// <param name="CardId">The id of the window's card as it is in that draft, if it is there at all.</param>
/// <param name="IsCurrent">The draft the canvas is showing, the only one whose cards can be changed.</param>
public sealed record DraftChoice(DraftDto Draft, int? CardId, bool IsCurrent)
{
    public string DisplayName => IsCurrent ? $"{Draft.DisplayName} (current)" : Draft.DisplayName;
    public bool HasCard => CardId is not null;
    public string? Hint => HasCard ? null : "Not in this draft";
}

/// <summary>
/// What a card's window is showing: the card itself, or, while looking back, its version in another draft, which can
/// only be read. Other drafts are read from the database, which has all there is of them: drafts cannot be switched
/// with anything unsaved.
/// </summary>
public partial class LookBackViewModel(DraftsViewModel drafts, StoryCanvasViewModel canvas) : ObservableObject
{
    private ICanvasCard? _card;

    /// <summary>The card whose writing is in the window.</summary>
    [ObservableProperty]
    private ICanvasCard? shown;

    /// <summary>The arrows of the other draft, while looking back.</summary>
    public IReadOnlyList<ArrowViewModel> ShownArrows { get; private set; } = [];

    /// <summary>The draft <see cref="Shown"/> is in.</summary>
    [ObservableProperty]
    private DraftDto? shownDraft;

    [ObservableProperty]
    private DraftDto? currentDraft;

    /// <summary>Another draft's version is showing, so nothing in the window can be changed.</summary>
    [ObservableProperty]
    private bool isLookingBack;

    /// <summary>The story's drafts, oldest first. Empty where there is nothing to look back on.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChoices))]
    private IReadOnlyList<DraftChoice> choices = [];

    [ObservableProperty]
    private DraftChoice? chosen;

    public bool HasChoices => Choices.Count > 1;

    /// <summary>The window has opened on a card, or closed (null). It starts on the card itself.</summary>
    public async Task Open(ICanvasCard? card)
    {
        _card = card;
        Chosen = null;
        Choices = [];
        CurrentDraft = drafts.SelectedDraft;
        ShowCard();

        // A card that was never saved cannot have been copied.
        var current = CurrentDraft;
        if (card is null or { IsNew: true } || current is null || drafts.Drafts.Count < 2)
            return;

        var versions = await canvas.VersionsOf(card);

        // The window may have moved on while they were being looked up.
        if (_card != card)
            return;

        Choices = drafts.Drafts
            .Select(x => new DraftChoice(x, versions.TryGetValue(x.DraftId, out var id) ? id : null, x == current))
            .ToList();
        Chosen = Choices.FirstOrDefault(x => x.IsCurrent);
    }

    [RelayCommand]
    private void Return() => Chosen = Choices.FirstOrDefault(x => x.IsCurrent);

    async partial void OnChosenChanged(DraftChoice? value)
    {
        // Null while the list is being replaced.
        if (value is null)
            return;

        if (value.IsCurrent || value.CardId is not { } id || _card is not { } card)
        {
            ShowCard();
            return;
        }

        var (cards, arrows) = await canvas.ReadDraft(value.Draft);

        // Another may have been chosen meanwhile.
        if (Chosen != value || _card != card)
            return;

        var version = cards.FirstOrDefault(x => x.GetType() == card.GetType() && StoryCanvasViewModel.IdOf(x) == id);
        if (version is null)
        {
            Return();
            return;
        }

        // Read only before the other writing arrives, so that none of it can be typed over.
        IsLookingBack = true;
        ShownDraft = value.Draft;
        ShownArrows = arrows;
        Shown = version;
    }

    // The card's own writing is back before it can be changed again.
    private void ShowCard()
    {
        ShownDraft = CurrentDraft;
        ShownArrows = [];
        Shown = _card;
        IsLookingBack = false;
    }
}

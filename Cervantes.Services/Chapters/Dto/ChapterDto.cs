using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;
using Cervantes.Services.Support;

namespace Cervantes.Services.Chapters.Dto;

public partial class ChapterDto(List<ISendMessage> updateSubscribers)
    : DtoBase<ChapterDto, Chapter>(updateSubscribers), ICanvasCard
{
    // Enough to fill a card's one line.
    private const int EXCERPT_LENGTH = 100;

    [ObservableProperty]
    private int chapterId;
    [ObservableProperty]
    private int draftId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Excerpt), nameof(WordCount), nameof(HasWords), nameof(WordBadge), nameof(WordsTip))]
    private string? text;
    [ObservableProperty]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    // The card's place on the canvas. Deliberately not named after Chapter.CanvasX/CanvasY, as for SceneDto: moving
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
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(new chapter)" : Name;

    /// <summary>
    /// How the text begins, on one line, for the card. A chapter can be very long, and laying all of it out on one
    /// line to show the start would be slow.
    /// </summary>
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

    // Counted once for each text: the draft's totals are added up again at every key.
    private string? _countedText;
    private int _wordCount;
    private int _characterCount;

    /// <summary>
    /// The words in the text. A word is anything between spaces with a letter or a digit in it, so a dash standing
    /// alone or a row of asterisks is not one.
    /// </summary>
    public int WordCount
    {
        get
        {
            CountText();
            return _wordCount;
        }
    }

    /// <summary>There is something to count.</summary>
    public bool HasWords => WordCount > 0;

    /// <summary>The words as a short number for the card's badge: 842, 1.2k, 12k.</summary>
    public string WordBadge => WordCount switch
    {
        < 1000 => WordCount.ToString(),
        < 10000 => $"{WordCount / 1000.0:0.#}k",
        _ => $"{WordCount / 1000}k"
    };

    /// <summary>The words in full, for the badge's tip.</summary>
    public string WordsTip => $"{WordCount:N0} {(WordCount == 1 ? "word" : "words")}";

    /// <summary>The characters in the text, spaces among them but not line breaks.</summary>
    public int CharacterCount
    {
        get
        {
            CountText();
            return _characterCount;
        }
    }

    private void CountText()
    {
        if (ReferenceEquals(_countedText, Text))
            return;

        _countedText = Text;
        _wordCount = 0;
        _characterCount = 0;

        // Whether the run of characters being read has been counted as a word yet.
        var counted = false;
        foreach (var rune in (Text ?? string.Empty).EnumerateRunes())
        {
            if (rune.Value is not ('\r' or '\n'))
                _characterCount++;

            if (Rune.IsWhiteSpace(rune))
            {
                counted = false;
            }
            else if (!counted && Rune.IsLetterOrDigit(rune))
            {
                counted = true;
                _wordCount++;
            }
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

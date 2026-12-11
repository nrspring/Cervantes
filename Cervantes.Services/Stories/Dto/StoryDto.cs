using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;
using Cervantes.Data.Support.Constants;

namespace Cervantes.Services.Stories.Dto;

public partial class StoryDto(List<ISendMessage> updateSubscribers)
    : DtoBase<StoryDto, Story>(updateSubscribers)
{
    [ObservableProperty]
    private int storyId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    private string? description;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    private string? status;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImage))]
    private byte[]? image;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChecksSpelling))]
    private bool isSpellCheckOff;
    [ObservableProperty]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    // Display-only values. Not entity properties, so DtoBase leaves them out of the change check.

    /// <summary>What the list shows.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(new story)" : Name;

    public string StatusLabel => LabelForStatus(Status);

    public bool HasImage => Image is not null;

    /// <summary>The way round the switch in the story's details reads.</summary>
    public bool ChecksSpelling
    {
        get => !IsSpellCheckOff;
        set => IsSpellCheckOff = !value;
    }

    public static string LabelForStatus(string? status) => status switch
    {
        StoryStatusConstants.STATUS_ON_HOLD => "On hold",
        _ => status ?? string.Empty
    };

    protected override async Task ProcessCheckForModelChanges()
    {
        await base.ProcessCheckForModelChanges();

        // The base compares values as text, and every byte[] reads the same, so a changed image needs its own check.
        if (_originalEntity is not null && !ReferenceEquals(Image, _originalEntity.Image))
        {
            HasChanges = true;
            IsSaveEnabled = !HasErrors;
        }
    }

    protected override Task<List<ValidationItemViewModel>> ImplementValidate()
    {
        var errors = new List<ValidationItemViewModel>();

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add(new(nameof(Name), "Name is required."));
        else if (Name.IndexOfAny(['\t', '\r', '\n']) >= 0)
            errors.Add(new(nameof(Name), "Name cannot contain tabs or line breaks."));

        if (Status is null || !StoryStatusConstants.All.Contains(Status))
            errors.Add(new(nameof(Status), "Choose a status."));

        return Task.FromResult(errors);
    }
}

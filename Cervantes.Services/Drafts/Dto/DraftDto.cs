using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.DTO;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Validation;
using Cervantes.Data.Entities;

namespace Cervantes.Services.Drafts.Dto;

public partial class DraftDto(List<ISendMessage> updateSubscribers)
    : DtoBase<DraftDto, Draft>(updateSubscribers)
{
    [ObservableProperty]
    private int draftId;
    [ObservableProperty]
    private int storyId;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string? name;
    [ObservableProperty]
    private string? description;
    [ObservableProperty]
    private bool isCheckpoint;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TakenAt))]
    private DateTime insertTimestamp;
    [ObservableProperty]
    private DateTime? updateTimestamp;

    /// <summary>What the draft menu shows.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(unnamed draft)" : Name;

    /// <summary>When it was stored, in the user's own time. For a checkpoint, when it was taken.</summary>
    public string TakenAt => DateTime.SpecifyKind(InsertTimestamp, DateTimeKind.Utc).ToLocalTime().ToString("g");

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

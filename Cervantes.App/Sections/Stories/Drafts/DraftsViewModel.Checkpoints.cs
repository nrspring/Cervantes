using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Services.Drafts.Dto;

namespace Cervantes.App.Sections.Stories.Drafts;

/// <summary>
/// The open story's checkpoints: frozen copies of a draft. Taking one leaves the user where they are; importing one
/// begins a new draft from it. Nothing here ever changes a draft that exists.
/// </summary>
public partial class DraftsViewModel
{
    private DraftDto? _checkpointOf;
    private string? _suggestedCheckpointName;

    /// <summary>Newest first.</summary>
    [ObservableProperty]
    private ObservableCollection<DraftDto> checkpoints = [];

    /// <summary>The checkpoint whose window is up: one being taken (<c>IsNew</c>) or one taken before.</summary>
    [ObservableProperty]
    private DraftDto? currentCheckpoint;

    /// <summary>The name of the draft a new checkpoint is being taken of.</summary>
    [ObservableProperty]
    private string checkpointOfName = string.Empty;

    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingCheckpointDelete;

    partial void OnCurrentCheckpointChanged(DraftDto? value) => IsConfirmingCheckpointDelete = false;

    [RelayCommand(CanExecute = nameof(CanAddDraft))]
    private async Task NewCheckpoint()
    {
        await unsaved.SaveNow();
        var story = _story;
        var draft = SelectedDraft;
        if (story is null || draft is null || unsaved.AnythingPending)
            return;

        var checkpoint = await draftService.CreateNewCheckpoint(story.StoryId, draft.DisplayName, []);
        if (_story != story)
            return;

        _checkpointOf = draft;
        _suggestedCheckpointName = checkpoint.Name;
        CheckpointOfName = draft.DisplayName;
        CurrentCheckpoint = checkpoint;
    }

    [RelayCommand]
    private void OpenCheckpoint(DraftDto checkpoint) => CurrentCheckpoint = checkpoint;

    [RelayCommand]
    private void CloseCheckpoint() => CurrentCheckpoint = null;

    /// <summary>A click outside the window. It does not throw away what has been typed for a new checkpoint.</summary>
    [RelayCommand]
    private void DismissCheckpoint()
    {
        if (CurrentCheckpoint is { IsNew: true } checkpoint
            && (checkpoint.Name != _suggestedCheckpointName || !string.IsNullOrWhiteSpace(checkpoint.Description)))
            return;

        CurrentCheckpoint = null;
    }

    /// <summary>Takes the checkpoint: copies the draft as it stands.</summary>
    [RelayCommand]
    private async Task KeepCheckpoint()
    {
        var checkpoint = CurrentCheckpoint;
        var draft = _checkpointOf;
        var list = Checkpoints;
        if (checkpoint is not { IsNew: true } || draft is null)
            return;

        IsSpinning = true;
        try
        {
            await unsaved.SaveNow();
            var result = await draftService.SaveItem(checkpoint, draft.DraftId);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save checkpoint", result.Reason ?? "The checkpoint could not be saved.");
                return;
            }

            list.Insert(0, checkpoint);
            CurrentCheckpoint = null;
            NotificationManager.ShowSaved("Checkpoint saved", $"“{draft.DisplayName}” is kept as it is now.");
        }
        finally
        {
            IsSpinning = false;
        }
    }

    /// <summary>Begins a new draft as a copy of the checkpoint, and puts it on the canvas.</summary>
    [RelayCommand(CanExecute = nameof(CanAddDraft))]
    private async Task ImportCheckpoint()
    {
        await unsaved.SaveNow();
        var story = _story;
        var checkpoint = CurrentCheckpoint;
        var list = Drafts;
        if (story is null || checkpoint is not { IsNew: false } || unsaved.AnythingPending)
            return;

        IsSpinning = true;
        try
        {
            var draft = await draftService.CreateNew(story.StoryId, list.Count, []);
            draft.Description = $"Imported from the checkpoint “{checkpoint.DisplayName}”.";

            var result = await draftService.SaveItem(draft, checkpoint.DraftId);
            if (!result.Succeeded)
            {
                Warn("Cannot import checkpoint", result.Reason ?? "The checkpoint could not be imported.");
                return;
            }

            list.Add(draft);
            CurrentCheckpoint = null;
            NotificationManager.ShowSaved(
                "Checkpoint imported", $"“{draft.DisplayName}” starts as a copy of “{checkpoint.DisplayName}”.");

            if (_story == story)
                await Choose(draft);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task DeleteCheckpoint()
    {
        var checkpoint = CurrentCheckpoint;
        var list = Checkpoints;
        if (checkpoint is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await draftService.DeleteDraft(checkpoint);
            if (!result.Succeeded)
            {
                Warn("Cannot delete checkpoint", result.Reason ?? "The checkpoint could not be deleted.");
                return;
            }

            CurrentCheckpoint = null;
            list.Remove(checkpoint);
        }
        finally
        {
            IsSpinning = false;
        }
    }
}

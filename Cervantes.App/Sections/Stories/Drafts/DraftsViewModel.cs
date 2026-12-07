using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Support.Constants;
using Cervantes.Data.Entities;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Stories.Dto;

namespace Cervantes.App.Sections.Stories.Drafts;

/// <summary>
/// The open story's drafts: which one the canvas is showing, and the one (<c>CurrentItem</c>) whose window is up.
/// Announces the chosen draft with <see cref="AppMessageConstants.DRAFT_CHOSEN"/>.
/// </summary>
public partial class DraftsViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    IDraftService draftService)
    : EditPanelViewModelBase<DraftDto, Draft>(parent, notificationManager)
{
    private sealed class StoryDrafts
    {
        public required ObservableCollection<DraftDto> Drafts { get; init; }
        public DraftDto? Chosen { get; set; }
    }

    // The load itself is kept, so two messages about one story cannot both give it a first draft.
    private readonly Dictionary<StoryDto, Task<StoryDrafts>> _byStory = [];
    private StoryDto? _story;
    private string? _suggestedName;

    [ObservableProperty]
    private ObservableCollection<DraftDto> drafts = [];

    /// <summary>The draft the canvas is showing. Null while no saved story is open.</summary>
    [ObservableProperty]
    private DraftDto? selectedDraft;

    /// <summary>For a new draft: start it with a copy of the chosen draft's scenes.</summary>
    [ObservableProperty]
    private bool copyScenes = true;

    [ObservableProperty]
    private string copyScenesLabel = string.Empty;

    /// <summary>The draft in the window is stored and is not the story's only one.</summary>
    [ObservableProperty]
    private bool canDelete;

    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName != nameof(CurrentItem))
            return;

        IsConfirmingDelete = false;
        CanDelete = CurrentItem is { IsNew: false } && Drafts.Count > 1;
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await base.SendMessage(parent, message, data);

        if (parent == this)
            return;

        switch (message)
        {
            case MessageConstants.ITEM_SELECTED when data is StoryDto story:
                await ShowStory(story);
                break;
            // A story saved for the first time can now have drafts.
            case AppMessageConstants.ITEM_SAVED when data is StoryDto saved && saved == _story && SelectedDraft is null:
                await ShowStory(saved);
                break;
            case MessageConstants.ITEM_DELETED when data is StoryDto removed:
                _byStory.Remove(removed);
                if (removed == _story)
                    await ShowStory(null);
                break;
            case MessageConstants.CATALOG_REFRESHED:
                _byStory.Clear();
                await ShowStory(null);
                break;
        }
    }

    private async Task ShowStory(StoryDto? story)
    {
        _story = story;
        CurrentItem = null;
        Drafts = [];
        await Choose(null);

        if (story is null || story.IsNew)
            return;

        if (!_byStory.TryGetValue(story, out var loading))
            _byStory[story] = loading = Load(story);

        var set = await loading;

        // Another story may have been chosen while this one was loading.
        if (_story != story)
            return;

        if (set.Drafts.Count == 0)
        {
            _byStory.Remove(story);
            Warn("Cannot open drafts", "The story's first draft could not be stored.");
            return;
        }

        Drafts = set.Drafts;
        await Choose(set.Chosen);
    }

    private async Task<StoryDrafts> Load(StoryDto story)
    {
        var drafts = await draftService.GetDrafts(story.StoryId, []);

        // The newest draft is the one most likely being worked on.
        return new StoryDrafts { Drafts = new(drafts), Chosen = drafts.LastOrDefault() };
    }

    private async Task Choose(DraftDto? draft)
    {
        SelectedDraft = draft;

        if (draft is not null && _story is not null && _byStory.TryGetValue(_story, out var loading) && loading.IsCompletedSuccessfully)
            loading.Result.Chosen = draft;

        await Parent.SendMessage(this, AppMessageConstants.DRAFT_CHOSEN, draft);
    }

    [RelayCommand]
    private Task ChooseDraft(DraftDto draft) => draft == SelectedDraft ? Task.CompletedTask : Choose(draft);

    [RelayCommand]
    private void EditDraft() => CurrentItem = SelectedDraft;

    [RelayCommand]
    private async Task NewDraft()
    {
        var story = _story;
        var source = SelectedDraft;
        if (story is null || source is null)
            return;

        var draft = await draftService.CreateNew(story.StoryId, Drafts.Count, []);
        if (_story != story)
            return;

        _suggestedName = draft.Name;
        CopyScenes = true;
        CopyScenesLabel = $"Start with the scenes from {source.DisplayName}";
        CurrentItem = draft;
    }

    /// <summary>
    /// Closes the window. A new draft is forgotten; changes to an existing one stay on it, marked as unsaved.
    /// </summary>
    [RelayCommand]
    private void CloseDraft() => CurrentItem = null;

    /// <summary>A click outside the window. It does not throw away what has been typed for a new draft.</summary>
    [RelayCommand]
    private void DismissDraft()
    {
        if (CurrentItem is { IsNew: true } draft
            && (draft.Name != _suggestedName || !string.IsNullOrWhiteSpace(draft.Description)))
            return;

        CurrentItem = null;
    }

    public override async Task SaveItem()
    {
        var draft = CurrentItem;
        if (draft is null)
            return;

        IsSpinning = true;
        try
        {
            var isNew = draft.IsNew;
            var result = await draftService.SaveItem(draft, isNew && CopyScenes ? SelectedDraft?.DraftId : null);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save draft", result.Reason ?? "The draft could not be saved.");
                return;
            }

            NotifySave();
            CurrentItem = null;

            if (isNew)
            {
                Drafts.Add(draft);
                await Choose(draft);
            }
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task Cancel()
    {
        var draft = CurrentItem;
        if (draft is null)
            return;

        if (draft.IsNew)
            CurrentItem = null;
        else
            await draft.RollBackChaneges();
    }

    [RelayCommand]
    private async Task Delete()
    {
        var draft = CurrentItem;
        if (draft is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await draftService.DeleteDraft(draft);
            if (!result.Succeeded)
            {
                Warn("Cannot delete draft", result.Reason ?? "The draft could not be deleted.");
                return;
            }

            CurrentItem = null;
            var at = Drafts.IndexOf(draft);
            Drafts.Remove(draft);
            await Parent.SendMessage(this, AppMessageConstants.DRAFT_DELETED, draft);

            if (draft == SelectedDraft)
                await Choose(Drafts[Math.Clamp(at, 0, Drafts.Count - 1)]);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

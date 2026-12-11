using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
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
    IDraftService draftService,
    UnsavedViewModel unsaved)
    : EditPanelViewModelBase<DraftDto, Draft>(parent, notificationManager)
{
    private sealed class StoryDrafts
    {
        public required ObservableCollection<DraftDto> Drafts { get; init; }
        public required ObservableCollection<DraftDto> Checkpoints { get; init; }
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

    /// <summary>For a new draft: the draft it starts as a copy of.</summary>
    [ObservableProperty]
    private DraftDto? sourceDraft;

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
            case AppMessageConstants.STORY_CLOSED:
                await ShowStory(null);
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
        CurrentCheckpoint = null;
        Drafts = [];
        Checkpoints = [];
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
        Checkpoints = set.Checkpoints;
        await Choose(set.Chosen);
    }

    private async Task<StoryDrafts> Load(StoryDto story)
    {
        var drafts = await draftService.GetDrafts(story.StoryId, []);

        // The newest draft is the one most likely being worked on.
        var checkpoints = await draftService.GetCheckpoints(story.StoryId, []);
        var set = new StoryDrafts { Drafts = new(drafts), Checkpoints = new(checkpoints), Chosen = drafts.LastOrDefault() };
        unsaved.Watch(set.Drafts);
        return set;
    }

    /// <summary>The drafts of every story looked at since the library was loaded.</summary>
    public IEnumerable<(StoryDto Story, DraftDto Draft)> LoadedDrafts => _byStory
        .Where(x => x.Value.IsCompletedSuccessfully)
        .SelectMany(x => x.Value.Result.Drafts.Select(draft => (x.Key, draft)));

    private async Task Choose(DraftDto? draft)
    {
        SelectedDraft = draft;

        if (draft is not null && _story is not null && _byStory.TryGetValue(_story, out var loading) && loading.IsCompletedSuccessfully)
            loading.Result.Chosen = draft;

        await Parent.SendMessage(this, AppMessageConstants.DRAFT_CHOSEN, draft);
    }

    public override Task Initialize()
    {
        // Switching and adding drafts wait until everything is saved or discarded.
        unsaved.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(UnsavedViewModel.HasUnsaved))
                return;

            ChooseDraftCommand.NotifyCanExecuteChanged();
            NewDraftCommand.NotifyCanExecuteChanged();
            NewCheckpointCommand.NotifyCanExecuteChanged();
            ImportCheckpointCommand.NotifyCanExecuteChanged();
        };

        return base.Initialize();
    }

    /// <summary>Choosing a draft is how it gets worked on.</summary>
    [RelayCommand(CanExecute = nameof(CanChooseDraft))]
    private async Task ChooseDraft(DraftDto draft)
    {
        if (draft == SelectedDraft)
            return;

        // The last few words typed are stored before the canvas changes.
        await unsaved.SaveNow();
        if (!unsaved.AnythingPending)
            await Choose(draft);
    }

    // The one on show stays lit; choosing it does nothing anyway.
    private bool CanChooseDraft(DraftDto? draft) => !unsaved.HasUnsaved || draft == SelectedDraft;

    /// <summary>The draft's own name and notes, and deleting it.</summary>
    [RelayCommand]
    private void EditDraft(DraftDto draft) => CurrentItem = draft;

    [RelayCommand(CanExecute = nameof(CanAddDraft))]
    private async Task NewDraft()
    {
        // The draft is copied from what is stored, so that must be everything.
        await unsaved.SaveNow();
        var story = _story;
        if (story is null || SelectedDraft is null || unsaved.AnythingPending)
            return;

        var draft = await draftService.CreateNew(story.StoryId, Drafts.Count, []);
        if (_story != story)
            return;

        _suggestedName = draft.Name;
        SourceDraft = SelectedDraft;
        CurrentItem = draft;
    }

    private bool CanAddDraft() => !unsaved.HasUnsaved;

    /// <summary>
    /// Closes the window. A new draft is forgotten; changes to an existing one are saved by themselves.
    /// </summary>
    [RelayCommand]
    private void CloseDraft() => CurrentItem = null;

    /// <summary>A click outside the window. It does not throw away what has been typed for a new draft.</summary>
    [RelayCommand]
    private void DismissDraft()
    {
        if (CurrentItem is { IsNew: true } draft
            && (draft.Name != _suggestedName || !string.IsNullOrWhiteSpace(draft.Description) || SourceDraft != SelectedDraft))
            return;

        CurrentItem = null;
    }

    public override async Task SaveItem()
    {
        var draft = CurrentItem;
        if (draft is null)
            return;

        var isNew = draft.IsNew;
        var source = isNew ? SourceDraft : null;
        if (isNew && source is null)
        {
            Warn("Cannot save draft", "Choose the draft to copy from.");
            return;
        }

        IsSpinning = true;
        try
        {
            var result = await draftService.SaveItem(draft, source?.DraftId);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save draft", result.Reason ?? "The draft could not be saved.");
                return;
            }

            NotificationManager.ShowSaved(
                isNew ? "Draft begun" : "Draft saved",
                isNew ? $"“{draft.DisplayName}” starts as a copy of “{source!.DisplayName}”." : $"“{draft.DisplayName}” is up to date.");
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

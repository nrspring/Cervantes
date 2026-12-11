using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.App.Support.Models;
using Cervantes.App.Support.Services;
using Cervantes.App.Support.Spelling;
using Cervantes.Data.Entities;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories.Edit;

public partial class StoryEditViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    IStoryService storyService,
    IImageService imageService,
    IFileDialogService fileDialogService)
    : EditPanelViewModelBase<StoryDto, Story>(parent, notificationManager)
{
    public IReadOnlyList<CodeOption> StatusOptions { get; } =
        [.. StoryStatusConstants.All.Select(code => new CodeOption(code, StoryDto.LabelForStatus(code)))];

    /// <summary>True while the details window is up over the canvas.</summary>
    [ObservableProperty]
    private bool isDetailsOpen;

    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    // The open story, listened to for its spelling switch.
    private StoryDto? _spelled;

    [RelayCommand]
    private void OpenDetails() => IsDetailsOpen = CurrentItem is not null;

    /// <summary>Closes the window. Changes are saved by themselves, or wait, marked, if they cannot be yet.</summary>
    [RelayCommand]
    private void CloseDetails() => IsDetailsOpen = false;

    /// <summary>
    /// Leaves the story for the library. Unsaved changes stay on it; a new story with nothing put into it is dropped.
    /// </summary>
    [RelayCommand]
    private async Task CloseStory()
    {
        var story = CurrentItem;
        if (story is null)
            return;

        CurrentItem = null;

        var isBlank = story.IsNew && story.Image is null
            && string.IsNullOrWhiteSpace(story.Name) && string.IsNullOrWhiteSpace(story.Description);
        await Parent.SendMessage(this, isBlank ? MessageConstants.ITEM_DELETED : AppMessageConstants.STORY_CLOSED, story);
    }

    // A half-answered "delete?" must not be waiting the next time the window opens, perhaps on another story.
    partial void OnIsDetailsOpenChanged(bool value) => IsConfirmingDelete = false;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(CurrentItem))
            FollowSpelling();

        // Deleted, discarded or reloaded away: there is nothing left to show details of.
        if (e.PropertyName == nameof(CurrentItem) && CurrentItem is null)
            IsDetailsOpen = false;
    }

    // Spelling is checked or not as the open story says.
    private void FollowSpelling()
    {
        if (_spelled is not null)
            _spelled.PropertyChanged -= OnStoryChanged;

        _spelled = CurrentItem;
        if (_spelled is not null)
            _spelled.PropertyChanged += OnStoryChanged;

        Speller.IsOn = _spelled?.ChecksSpelling ?? true;
    }

    private void OnStoryChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StoryDto.IsSpellCheckOff))
            Speller.IsOn = _spelled!.ChecksSpelling;
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await base.SendMessage(parent, message, data);

        // The open story can also be removed from outside this panel, by "Discard all".
        if (parent != this && message == MessageConstants.ITEM_DELETED && data == CurrentItem)
            CurrentItem = null;

        // Choosing a story shows its canvas. A story that has never been saved needs its details first.
        if (parent != this && message == MessageConstants.ITEM_SELECTED && data is StoryDto item)
            IsDetailsOpen = item.IsNew;
    }

    public override async Task SaveItem()
    {
        if (CurrentItem is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await storyService.SaveItem(CurrentItem);

            // Refused. Leave the edit as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save story", result.Reason ?? "The story could not be saved.");
                return;
            }

            NotificationManager.ShowSaved("Story saved", $"“{CurrentItem.Name}” is safe on your shelf.");
            await Parent.SendMessage(this, AppMessageConstants.ITEM_SAVED, CurrentItem);
            IsDetailsOpen = false;
        }
        finally
        {
            IsSpinning = false;
        }
    }

    /// <summary>Puts the chosen picture on the story. Like any other field, it is stored when the story is saved.</summary>
    [RelayCommand]
    private async Task UploadImage()
    {
        // Another story can be selected while the file is being chosen or converted; the picture belongs to this one.
        var item = CurrentItem;
        if (item is null)
            return;

        try
        {
            var content = await fileDialogService.PickImageToOpen();
            if (content is null)
                return;

            IsSpinning = true;
            var prepared = await Task.Run(() => imageService.PrepareForStorage(content));
            if (prepared.Content is null)
            {
                Warn("Cannot use that image", prepared.Reason ?? "The image could not be read.");
                return;
            }

            item.Image = prepared.Content;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Warn("Cannot open that file", ex.Message);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private void RemoveImage()
    {
        if (CurrentItem is not null)
            CurrentItem.Image = null;
    }

    [RelayCommand]
    private async Task Delete()
    {
        if (CurrentItem is null)
            return;

        IsSpinning = true;
        try
        {
            var removed = CurrentItem;
            var result = await storyService.DeleteStory(removed);

            // Refused. Leave it selected so the user can read why, instead of wondering why nothing happened.
            if (!result.Succeeded)
            {
                Warn("Cannot delete story", result.Reason ?? "The story could not be deleted.");
                return;
            }

            CurrentItem = null;
            await Parent.SendMessage(this, MessageConstants.ITEM_DELETED, removed);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

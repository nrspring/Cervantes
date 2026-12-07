using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.Models;
using Cervantes.App.Support.Services;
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

            NotifySave();
            await Parent.SendMessage(this, AppMessageConstants.ITEM_SAVED, CurrentItem);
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
    private async Task Cancel()
    {
        if (CurrentItem is null)
            return;

        if (CurrentItem.IsNew)
        {
            // A brand-new story has no saved state to revert to, so discard it.
            var removed = CurrentItem;
            CurrentItem = null;
            await Parent.SendMessage(this, MessageConstants.ITEM_DELETED, removed);
        }
        else
        {
            await CurrentItem.RollBackChaneges();
        }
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

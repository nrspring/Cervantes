using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Support.Services;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories;

/// <summary>The stories being written: a list on the left, the chosen one on the right.</summary>
public partial class StoriesViewModel(
    ISendMessage mainWindow,
    INotificationManager notificationManager,
    IStoryService storyService,
    IImageService imageService,
    IFileDialogService fileDialogService) : PageViewModel(mainWindow)
{
    [ObservableProperty]
    private StoriesCatalogViewModel catalogPanel = null!;

    [ObservableProperty]
    private StoryEditViewModel editPanel = null!;

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await Task.WhenAll(
            CatalogPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            EditPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask);
    }

    public override async Task Initialize()
    {
        CatalogPanel = new(this, notificationManager, storyService);
        EditPanel = new(this, notificationManager, storyService, imageService, fileDialogService);

        await Task.WhenAll(CatalogPanel.Initialize(), EditPanel.Initialize());
    }
}

using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Support.Services;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories;

/// <summary>The stories being written: a list on the left, the chosen one's canvas on the right.</summary>
public partial class StoriesViewModel(
    ISendMessage mainWindow,
    INotificationManager notificationManager,
    IStoryService storyService,
    IImageService imageService,
    IFileDialogService fileDialogService,
    IDraftService draftService,
    ISceneService sceneService) : PageViewModel(mainWindow)
{
    [ObservableProperty]
    private StoriesCatalogViewModel catalogPanel = null!;

    [ObservableProperty]
    private StoryEditViewModel editPanel = null!;

    [ObservableProperty]
    private DraftsViewModel draftsPanel = null!;

    [ObservableProperty]
    private StoryCanvasViewModel canvasPanel = null!;

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await Task.WhenAll(
            CatalogPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            EditPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            DraftsPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            CanvasPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask);
    }

    public override async Task Initialize()
    {
        CatalogPanel = new(this, notificationManager, storyService);
        EditPanel = new(this, notificationManager, storyService, imageService, fileDialogService);

        DraftsPanel = new(this, notificationManager, draftService);
        CanvasPanel = new(this, notificationManager, sceneService);

        await Task.WhenAll(CatalogPanel.Initialize(), EditPanel.Initialize(), DraftsPanel.Initialize(), CanvasPanel.Initialize());
    }
}

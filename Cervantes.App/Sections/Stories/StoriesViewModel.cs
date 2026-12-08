using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Characters;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.Services;
using Cervantes.Services.Characters.Interfaces;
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
    ISceneService sceneService,
    ISceneLinkService sceneLinkService,
    ICharacterService characterService,
    ICharacterLinkService characterLinkService) : PageViewModel(mainWindow)
{
    [ObservableProperty]
    private StoriesCatalogViewModel catalogPanel = null!;

    [ObservableProperty]
    private StoryEditViewModel editPanel = null!;

    [ObservableProperty]
    private DraftsViewModel draftsPanel = null!;

    [ObservableProperty]
    private StoryCanvasViewModel canvasPanel = null!;

    [ObservableProperty]
    private CharactersViewModel charactersPanel = null!;

    [ObservableProperty]
    private UnsavedViewModel unsaved = null!;

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await Task.WhenAll(
            CatalogPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            EditPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            DraftsPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            CanvasPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            CharactersPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask);

        // Deleting and reloading take unsaved things with them.
        if (message is MessageConstants.ITEM_DELETED or MessageConstants.CATALOG_REFRESHED or AppMessageConstants.DRAFT_DELETED)
            Unsaved?.Recount();
    }

    public override async Task Initialize()
    {
        Unsaved = new(this, notificationManager, storyService, draftService, sceneService, characterService);
        CatalogPanel = new(this, notificationManager, storyService, Unsaved);
        EditPanel = new(this, notificationManager, storyService, imageService, fileDialogService);

        DraftsPanel = new(this, notificationManager, draftService, Unsaved);
        CanvasPanel = new(this, notificationManager, sceneService, sceneLinkService, characterService, characterLinkService, Unsaved);
        CharactersPanel = new(this, notificationManager, characterService, CanvasPanel);
        Unsaved.Attach(CatalogPanel, DraftsPanel, CanvasPanel, CharactersPanel);

        await Task.WhenAll(
            CatalogPanel.Initialize(), EditPanel.Initialize(), DraftsPanel.Initialize(), CanvasPanel.Initialize(),
            CharactersPanel.Initialize());
    }
}

using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Chapters;
using Cervantes.App.Sections.Stories.Characters;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Sections.Stories.Export;
using Cervantes.App.Sections.Stories.Notes;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.Services;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Export.Interfaces;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Settings.Interfaces;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories;

/// <summary>The stories being written: the library of them, or the canvas of the one that is open.</summary>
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
    ICharacterLinkService characterLinkService,
    IChapterService chapterService,
    IChapterLinkService chapterLinkService,
    ISceneChapterLinkService sceneChapterLinkService,
    INoteService noteService,
    INoteLinkService noteLinkService,
    IStartNodeService startNodeService,
    IBookService bookService,
    ISettingsService settingsService,
    ITextExportService textExportService) : PageViewModel(mainWindow)
{
    /// <summary>A story is open: its canvas has the whole window.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsMenu))]
    private bool isStoryOpen;

    /// <summary>The main window's menu is there on the library only.</summary>
    public bool ShowsMenu => !IsStoryOpen;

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
    private ChaptersViewModel chaptersPanel = null!;

    [ObservableProperty]
    private NotesViewModel notesPanel = null!;

    [ObservableProperty]
    private UnsavedViewModel unsaved = null!;

    [ObservableProperty]
    private ExportViewModel exportPanel = null!;

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await Task.WhenAll(
            CatalogPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            EditPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            DraftsPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            CanvasPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            CharactersPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            ChaptersPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask,
            NotesPanel?.SendMessage(parent, message, data) ?? Task.CompletedTask);

        // Deleting and reloading take unsaved things with them.
        if (message is MessageConstants.ITEM_DELETED or MessageConstants.CATALOG_REFRESHED or AppMessageConstants.DRAFT_DELETED)
            Unsaved?.Recount();
    }

    public override async Task Initialize()
    {
        Unsaved = new(this, notificationManager, storyService, draftService, sceneService, characterService, chapterService, noteService);
        CatalogPanel = new(this, notificationManager, storyService, Unsaved);
        EditPanel = new(this, notificationManager, storyService, imageService, fileDialogService);
        EditPanel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditPanel.CurrentItem))
                IsStoryOpen = EditPanel.CurrentItem is not null;
        };

        DraftsPanel = new(this, notificationManager, draftService, Unsaved);
        CanvasPanel = new(this, notificationManager, sceneService, sceneLinkService, characterService, characterLinkService,
            chapterService, chapterLinkService, sceneChapterLinkService, noteService, noteLinkService, startNodeService, DraftsPanel, Unsaved);
        CharactersPanel = new(this, notificationManager, characterService, CanvasPanel);
        ChaptersPanel = new(this, notificationManager, chapterService, CanvasPanel);
        NotesPanel = new(this, notificationManager, noteService, CanvasPanel);
        Unsaved.Attach(CatalogPanel, DraftsPanel, CanvasPanel, CharactersPanel, ChaptersPanel, NotesPanel);
        ExportPanel = new(this, notificationManager, bookService, settingsService, fileDialogService, textExportService);

        await Task.WhenAll(
            CatalogPanel.Initialize(), EditPanel.Initialize(), DraftsPanel.Initialize(), CanvasPanel.Initialize(),
            CharactersPanel.Initialize(), ChaptersPanel.Initialize(), NotesPanel.Initialize());
    }
}

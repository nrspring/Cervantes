using Avalonia.Controls.Notifications;
using Cervantes.Mvvm.Implementations;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Models;
using Cervantes.App.Sections.Stories;
using Cervantes.App.Support.Constants;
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

namespace Cervantes.App.Support.Services;

public class CervantesPageFactory(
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
    ITextExportService textExportService) : PageFactory
{
    public override Task PopulatePageViewModelFactories(ISendMessage mainWindow)
    {
        // Menu order follows registration order.
        _pageViewModelFactories.Add(new PageFactoryItemGenerator
        {
            Title = "Stories",
            ShortTitle = "ST",
            Name = SectionConstants.STORIES,
            FactoryFunction = () => new PageFactoryItem
            {
                Name = SectionConstants.STORIES,
                PageViewModel = new StoriesViewModel(mainWindow, notificationManager, storyService, imageService, fileDialogService, draftService, sceneService, sceneLinkService, characterService, characterLinkService, chapterService, chapterLinkService, sceneChapterLinkService, noteService, noteLinkService, startNodeService, bookService, settingsService, textExportService),
                Control = new StoriesView()
            }
        });

        return Task.CompletedTask;
    }
}

using Avalonia.Controls.Notifications;
using NRS.Mvvm.Implementations;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.Models;
using Cervantes.App.Sections.Stories;
using Cervantes.App.Support.Constants;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Support.Services;

public class CervantesPageFactory(
    INotificationManager notificationManager,
    IStoryService storyService,
    IImageService imageService,
    IFileDialogService fileDialogService) : PageFactory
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
                PageViewModel = new StoriesViewModel(mainWindow, notificationManager, storyService, imageService, fileDialogService),
                Control = new StoriesView()
            }
        });

        return Task.CompletedTask;
    }
}

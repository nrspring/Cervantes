using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using System.Collections.ObjectModel;
using Cervantes.App.Support.Constants;
using Cervantes.Data.Entities;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories.Catalog;

public partial class StoriesCatalogViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    IStoryService storyService)
    : CatalogPanelViewModelBase<StoryDto, Story>(parent, notificationManager)
{
    /// <summary>What the list shows: <see cref="CatalogPanelViewModelBase{TCatalogDto,TEntity}.Catalog"/> by name.</summary>
    [ObservableProperty]
    private ObservableCollection<StoryDto> sortedCatalog = [];

    [ObservableProperty]
    private bool isEmpty = true;

    protected override async Task PopulateCatalog()
    {
        IsSpinning = true;
        try
        {
            var items = await storyService.GetStories([Parent]);

            Catalog.Clear();
            foreach (var item in items)
                Catalog.Add(item);

            Sort();
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task AddItem()
    {
        var newItem = await storyService.CreateNew([Parent]);
        Catalog.Add(newItem);
        Sort();
        CheckSaveEnabled();
        await Parent.SendMessage(this, MessageConstants.ITEM_SELECTED, newItem);
    }

    private void Sort()
    {
        SortedCatalog.Clear();
        foreach (var item in Catalog.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            SortedCatalog.Add(item);

        IsEmpty = SortedCatalog.Count == 0;
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        if (parent != this)
        {
            if (message == MessageConstants.ITEM_DELETED && data is StoryDto removed)
            {
                Catalog.Remove(removed);
                SortedCatalog.Remove(removed);
                IsEmpty = SortedCatalog.Count == 0;
                CheckSaveEnabled();
                return;
            }

            if (message == AppMessageConstants.ITEM_SAVED)
            {
                Sort();
                return;
            }
        }

        await base.SendMessage(parent, message, data);
    }
}

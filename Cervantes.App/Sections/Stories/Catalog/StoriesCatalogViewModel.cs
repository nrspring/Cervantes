using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using System.Collections.ObjectModel;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.Data.Entities;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.App.Sections.Stories.Catalog;

public partial class StoriesCatalogViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    IStoryService storyService,
    UnsavedViewModel unsaved)
    : CatalogPanelViewModelBase<StoryDto, Story>(parent, notificationManager)
{
    /// <summary>What the list shows: <see cref="CatalogPanelViewModelBase{TCatalogDto,TEntity}.Catalog"/> by name.</summary>
    [ObservableProperty]
    private ObservableCollection<StoryDto> sortedCatalog = [];

    [ObservableProperty]
    private bool isEmpty = true;

    /// <summary>"No stories yet", "1 story", "6 stories".</summary>
    [ObservableProperty]
    private string countLabel = string.Empty;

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

    /// <summary>Reloading replaces everything on the page, so anything unsaved is asked about first.</summary>
    public override async Task RefreshCatalog()
    {
        if (await unsaved.SettleBeforeReloading())
            await base.RefreshCatalog();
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

        UpdateCount();
    }

    private void UpdateCount()
    {
        IsEmpty = SortedCatalog.Count == 0;
        CountLabel = SortedCatalog.Count switch
        {
            0 => "No stories yet",
            1 => "1 story",
            var n => $"{n} stories"
        };
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        if (parent != this)
        {
            if (message == MessageConstants.ITEM_DELETED && data is StoryDto removed)
            {
                Catalog.Remove(removed);
                SortedCatalog.Remove(removed);
                UpdateCount();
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

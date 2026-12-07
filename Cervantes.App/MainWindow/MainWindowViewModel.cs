using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.Models;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.Services;
using Cervantes.Data.Support.Constants;
using System.Collections.ObjectModel;

namespace Cervantes.App.MainWindow;

public partial class MainWindowViewModel(IPageFactory pageFactory) : SpinningViewModelBase, ISendMessage
{
    private readonly IPageFactory _pageFactory = pageFactory;

    [ObservableProperty]
    private PageViewModel? currentViewModel;

    [ObservableProperty]
    private Control? currentView;

    [ObservableProperty]
    private ObservableCollection<PageFactoryCatalogItem> pageCatalog = [];

    [ObservableProperty]
    private bool isMenuOpen;

    [ObservableProperty]
    private bool isDatabaseUnavailable;

    [ObservableProperty]
    private string unavailableMessage = string.Empty;

    public string DatabasePath => DatabaseConstants.DB_FILE_PATH;

    public async Task Initialize()
    {
        if (DatabaseConstants.IsDatabaseRequired && !DatabaseAvailability.IsAvailable())
        {
            UnavailableMessage = "Cervantes could not open its database. Check that the file exists and is not in use, then try again.";
            IsDatabaseUnavailable = true;
            return;
        }

        IsDatabaseUnavailable = false;
        IsSpinning = true;
        try
        {
            await _pageFactory.PopulatePageViewModelFactories(this);
            PopulatePageCatalog();
            await LoadPage(SectionConstants.DASHBOARD);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    public async Task RetryDatabase() => await Initialize();

    [RelayCommand]
    public void ExitApplication() =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    [RelayCommand]
    public void HandleHamburgerClicked() => IsMenuOpen = !IsMenuOpen;

    [RelayCommand]
    public async Task HandleMenuItemClicked(string pageName)
    {
        if (CurrentViewModel is not null && !await CurrentViewModel.CanNavigateAwayAsync())
            return;

        await LoadPage(pageName);
    }

    public async Task SendMessage(object parent, string message, object? data = null)
    {
        if (message == MessageConstants.NAVIGATE_TO_PAGE && data is PageNavigation navigation)
            await NavigateTo(navigation);
    }

    /// <summary>Opens a page for a page that asked to, then hands the page the message it wanted delivered once it is showing.</summary>
    private async Task NavigateTo(PageNavigation navigation)
    {
        if (CurrentViewModel is not null && !await CurrentViewModel.CanNavigateAwayAsync())
            return;

        await LoadPage(navigation.PageName);

        if (navigation.Message is not null && CurrentViewModel is not null)
            await CurrentViewModel.SendMessage(this, navigation.Message, navigation.Data);
    }

    private void PopulatePageCatalog()
    {
        var catalog = _pageFactory.GetPageCatalog(this);
        PageCatalog.Clear();
        foreach (var catalogItem in catalog)
        {
            PageCatalog.Add(catalogItem);
        }
    }

    private async Task LoadPage(string pageName)
    {
        IsSpinning = true;
        try
        {
            var item = await _pageFactory.GetPage(this, pageName);

            if (pageName == SectionConstants.DASHBOARD)
                await item.PageViewModel.Initialize();

            CurrentViewModel = item.PageViewModel;
            CurrentView = item.Control;

            foreach (var catalogItem in PageCatalog)
            {
                catalogItem.IsCurrent = catalogItem.Name == pageName;
            }
        }
        finally
        {
            IsSpinning = false;
        }
    }
}

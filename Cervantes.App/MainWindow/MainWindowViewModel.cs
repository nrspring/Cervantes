using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Models;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.Services;
using Cervantes.Services.Database.Interfaces;
using Cervantes.Services.Interfaces;
using Cervantes.Services.Settings.Interfaces;
using System.Collections.ObjectModel;

namespace Cervantes.App.MainWindow;

public partial class MainWindowViewModel(
    IPageFactory pageFactory,
    ISettingsService settingsService,
    IDatabaseService databaseService,
    IFolderPickerService folderPickerService,
    IAppConfig appConfig,
    INotificationManager notificationManager) : SpinningViewModelBase, ISendMessage
{
    private readonly IPageFactory _pageFactory = pageFactory;
    private DispatcherTimer? _backupTimer;
    private string? _lastBackupFailure;

    [ObservableProperty]
    private PageViewModel? currentViewModel;

    [ObservableProperty]
    private Control? currentView;

    [ObservableProperty]
    private ObservableCollection<PageFactoryCatalogItem> pageCatalog = [];

    [ObservableProperty]
    private bool isMenuOpen;

    /// <summary>True while Cervantes is asking where to keep the database. Nothing else works until that is answered.</summary>
    [ObservableProperty]
    private bool isDatabasePromptVisible;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseDatabaseFolderCommand))]
    private string databaseFolderPath = string.Empty;

    [ObservableProperty]
    private string? databaseError;

    [ObservableProperty]
    private string databasePromptMessage = string.Empty;

    public string SuggestedDatabaseFolder => appConfig.SuggestedDatabaseFolder;

    public async Task Initialize()
    {
        settingsService.Load();

        if (!settingsService.HasUsableDatabase)
        {
            // Either a first run, or the database chosen last time has gone (moved, deleted, drive missing).
            ShowDatabasePrompt(settingsService.DatabasePath is { } missing
                ? $"Cervantes can't find your database:\n{missing}\nChoose its folder again, or pick a new place. A folder without a database gets a new, empty one."
                : "Cervantes keeps your data in a database file on this computer. Choose the folder it should be in.");
            return;
        }

        IsSpinning = true;
        try
        {
            var opened = await Task.Run(() => databaseService.CreateOrUpdate(settingsService.DatabasePath!));
            if (!opened.Succeeded)
            {
                ShowDatabasePrompt("Your database couldn't be opened. Try again, or choose another folder.", opened.Reason);
                return;
            }

            IsDatabasePromptVisible = false;
            await BackUpDaily();
            StartDailyBackups();
            await _pageFactory.PopulatePageViewModelFactories(this);
            PopulatePageCatalog();
            await LoadPage(SectionConstants.STORIES);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    /// <summary>Checks every hour, so that a session running past midnight gets the next day's copy too.</summary>
    private void StartDailyBackups()
    {
        if (_backupTimer is not null)
            return;

        _backupTimer = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
        _backupTimer.Tick += async (_, _) => await BackUpDaily();
        _backupTimer.Start();
    }

    private async Task BackUpDaily()
    {
        if (settingsService.DatabasePath is not { } path)
            return;

        var result = await Task.Run(() => databaseService.BackUpDaily(path));

        // Said once, not every hour.
        if (!result.Succeeded && result.Reason != _lastBackupFailure)
            notificationManager.Show(new Notification("No backup today", result.Reason, NotificationType.Warning));
        _lastBackupFailure = result.Succeeded ? null : result.Reason;
    }

    private void ShowDatabasePrompt(string message, string? error = null)
    {
        DatabasePromptMessage = message;
        DatabaseFolderPath = settingsService.DatabaseFolder ?? appConfig.SuggestedDatabaseFolder;
        DatabaseError = error;
        IsDatabasePromptVisible = true;
    }

    [RelayCommand]
    public async Task BrowseDatabaseFolder()
    {
        var picked = await folderPickerService.PickFolderAsync("Choose the folder to keep your database in", DatabaseFolderPath);
        if (picked is not null)
            DatabaseFolderPath = picked;
    }

    [RelayCommand]
    public void UseSuggestedDatabaseFolder() => DatabaseFolderPath = appConfig.SuggestedDatabaseFolder;

    [RelayCommand(CanExecute = nameof(CanUseDatabaseFolder))]
    public async Task UseDatabaseFolder()
    {
        var folder = DatabaseFolderPath;
        var result = await Task.Run(() => settingsService.SetDatabaseFolder(folder));
        if (!result.Succeeded)
        {
            DatabaseError = result.Reason;
            return;
        }

        await Initialize();
    }

    private bool CanUseDatabaseFolder() => !string.IsNullOrWhiteSpace(DatabaseFolderPath);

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

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.App.MainWindow;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.App.Support.Services;
using Cervantes.Data.Support.Extensions;
using Cervantes.Services.Support.ExtensionMethods;

namespace Cervantes.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override async void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        var collection = new ServiceCollection();
        var mainWindow = new MainWindow.MainWindow();
        desktop.MainWindow = mainWindow;

        // The panel view models in Cervantes.Mvvm report saves and refusals through this.
        // At the bottom, clear of the unsaved-changes warning and its button at the top.
        collection.AddSingleton<INotificationManager>(
            new WindowNotificationManager(mainWindow) { Position = NotificationPosition.BottomRight });
        RegisterServices(collection);

        var serviceProvider = collection.BuildServiceProvider();
        var mainViewModel = serviceProvider.GetRequiredService<MainWindowViewModel>();
        mainWindow.DataContext = mainViewModel;

        base.OnFrameworkInitializationCompleted();

        await mainViewModel.Initialize();
    }

    private void RegisterServices(IServiceCollection services)
    {
        services.AddMemoryCache();
        AddViewModels(services);
        services.AddSingleton<IDbSettings, AppSettings>();
        services.RegisterAppDependencies();
        services.RegisterServicesDependencies();

        services.RegisterRepositories();
    }

    private static void AddViewModels(IServiceCollection services) =>
        services.AddSingleton<MainWindowViewModel>();
}

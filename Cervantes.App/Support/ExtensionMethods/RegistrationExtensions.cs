using Microsoft.Extensions.DependencyInjection;
using Cervantes.Mvvm.Interfaces;
using Cervantes.App.Support.Services;
using Cervantes.Services.Interfaces;

namespace Cervantes.App.Support.ExtensionMethods;

public static class RegistrationExtensions
{
    public static IServiceCollection RegisterAppDependencies(this IServiceCollection services)
    {
        services.AddSingleton<IPageFactory, CervantesPageFactory>();
        services.AddSingleton<IAppConfig, AppConfig>();
        services.AddSingleton<IFolderPickerService, FolderPickerService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();

        return services;
    }
}

using Microsoft.Extensions.DependencyInjection;

namespace Cervantes.Services.Support.ExtensionMethods;

public static class RegistrationExtensions
{
    public static IServiceCollection RegisterServicesDependencies(this IServiceCollection services)
    {
        return services;
    }
}

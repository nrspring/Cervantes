using Microsoft.Extensions.DependencyInjection;
using NRS.Data.Sqlite.Interfaces;
using Cervantes.Data.Implementations;

namespace Cervantes.Data.Support.Extensions;

/// <summary>
/// Companion to the generated half of this class. Once an entity has the [EntityRepository] attribute, the
/// source generator emits RegisterRepositories(); registrations written by hand go here.
/// </summary>
public static partial class RegistrationExtensions
{
    public static IServiceCollection RegisterCustomRepositories(this IServiceCollection services)
    {
        services.AddSingleton<INrsDbContextFactory<CervantesContext>, CervantesContextFactory>();
        return services;
    }
}

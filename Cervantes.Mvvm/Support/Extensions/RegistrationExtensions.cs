using Microsoft.Extensions.DependencyInjection;
//using Cervantes.Mvvm.Implementations;
//using Cervantes.Mvvm.Interfaces;

namespace Cervantes.Mvvm.Support.Extensions
{
    public static class RegistrationExtensions
    {
        public static IServiceCollection RegisterMvvmDependencies(this IServiceCollection services)
        {
            //services.AddScoped<IPageViewModelFactory, PageViewModelFactory>();

            return services;
        }
    }
}
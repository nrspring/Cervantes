using Cervantes.Services.Interfaces;

namespace Cervantes.App.Support.Services;

public class AppConfig : IAppConfig
{
    private const string CacheLocation = @"C:\Users\nrspring\OneDrive\Dev\Personal\Cervantes\Cache";

    public string AppCacheLocation => CacheLocation;
}

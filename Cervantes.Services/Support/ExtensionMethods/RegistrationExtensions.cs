using Microsoft.Extensions.DependencyInjection;
using Cervantes.Services.Chapters.Implementations;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Implementations;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Database.Implementations;
using Cervantes.Services.Database.Interfaces;
using Cervantes.Services.Drafts.Implementations;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Export.Implementations;
using Cervantes.Services.Export.Interfaces;
using Cervantes.Services.Images.Implementations;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Notes.Implementations;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Scenes.Implementations;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Settings.Implementations;
using Cervantes.Services.Settings.Interfaces;
using Cervantes.Services.StartNodes.Implementations;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Stories.Implementations;
using Cervantes.Services.Stories.Interfaces;

namespace Cervantes.Services.Support.ExtensionMethods;

public static class RegistrationExtensions
{
    public static IServiceCollection RegisterServicesDependencies(this IServiceCollection services)
    {
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IDatabaseService, DatabaseService>();
        services.AddSingleton<IImageService, ImageService>();
        services.AddSingleton<IBookService, BookService>();
        services.AddScoped<IStoryService, StoryService>();
        services.AddScoped<IDraftService, DraftService>();
        services.AddScoped<ISceneService, SceneService>();
        services.AddScoped<ISceneLinkService, SceneLinkService>();
        services.AddScoped<ICharacterService, CharacterService>();
        services.AddScoped<ICharacterLinkService, CharacterLinkService>();
        services.AddScoped<IChapterService, ChapterService>();
        services.AddScoped<IChapterLinkService, ChapterLinkService>();
        services.AddScoped<ISceneChapterLinkService, SceneChapterLinkService>();
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<INoteLinkService, NoteLinkService>();
        services.AddScoped<IStartNodeService, StartNodeService>();
        services.AddScoped<ITextExportService, TextExportService>();
        return services;
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Chapters;
using Cervantes.App.Sections.Stories.Characters;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Unsaved;

/// <summary>
/// Everything on the page that has not been saved: "Save all" and "Discard all" at the top, and the question asked
/// before discarding, reloading the library or closing the app.
/// </summary>
public partial class UnsavedViewModel(
    PageViewModel page,
    INotificationManager notificationManager,
    IStoryService storyService,
    IDraftService draftService,
    ISceneService sceneService,
    ICharacterService characterService,
    IChapterService chapterService) : ObservableObject
{
    private enum Answer { Cancel, Skip, Save }

    /// <summary>How many unsaved things are named before the rest are only counted.</summary>
    private const int NAMED = 8;

    /// <summary>One thing waiting to be saved. <c>Place</c> is the story and draft it is in, if it is in one.</summary>
    private sealed record Pending(
        string Kind, string Name, string? Place, bool HasErrors, Func<Task<OperationResult>> Save, Func<Task> Discard)
    {
        public string Line => Place is null ? $"{Kind}: {Name}" : $"{Kind}: {Name} ({Place})";
    }

    private StoriesCatalogViewModel? _catalog;
    private DraftsViewModel? _drafts;
    private StoryCanvasViewModel? _canvas;
    private CharactersViewModel? _characters;
    private ChaptersViewModel? _chapters;
    private TaskCompletionSource<Answer>? _answer;
    private bool _recountQueued;

    [ObservableProperty]
    private bool hasUnsaved;

    /// <summary>"1 scene has unsaved changes".</summary>
    [ObservableProperty]
    private string summary = string.Empty;

    /// <summary>"1 scene and 2 chapters", heading the card shown over the two buttons.</summary>
    [ObservableProperty]
    private string counts = string.Empty;

    /// <summary>The first few unsaved things, for that card.</summary>
    [ObservableProperty]
    private IReadOnlyList<UnsavedItem> items = [];

    /// <summary>"and 3 more", when there are too many to name.</summary>
    [ObservableProperty]
    private string more = string.Empty;

    /// <summary>True while the question is up.</summary>
    [ObservableProperty]
    private bool isAsking;

    [ObservableProperty]
    private string question = string.Empty;

    [ObservableProperty]
    private string saveLabel = string.Empty;

    [ObservableProperty]
    private string skipLabel = string.Empty;

    /// <summary>Going on without saving would throw the changes away.</summary>
    [ObservableProperty]
    private bool skipLoses;

    public void Attach(
        StoriesCatalogViewModel catalog, DraftsViewModel drafts, StoryCanvasViewModel canvas, CharactersViewModel characters,
        ChaptersViewModel chapters)
    {
        _catalog = catalog;
        _drafts = drafts;
        _canvas = canvas;
        _characters = characters;
        _chapters = chapters;
        Watch(catalog.Catalog);
    }

    /// <summary>Keeps the button up to date with a list of stories, drafts, scenes, characters or chapters.</summary>
    public void Watch<T>(ObservableCollection<T> items) where T : INotifyPropertyChanged
    {
        items.CollectionChanged += (_, e) =>
        {
            foreach (var item in e.NewItems?.OfType<T>() ?? [])
                Watch(item);

            Recount();
        };

        foreach (var item in items)
            Watch(item);

        Recount();
    }

    private void Watch(INotifyPropertyChanged item)
    {
        item.PropertyChanged -= OnItemChanged;
        item.PropertyChanged += OnItemChanged;
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is "HasChanges" or "Name")
            Recount();
    }

    /// <summary>Counts again once whatever is happening now has finished.</summary>
    public void Recount()
    {
        if (_recountQueued)
            return;

        _recountQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _recountQueued = false;
            var pending = Everything();

            HasUnsaved = pending.Count > 0;
            Summary = Describe(pending);
            Counts = Count(pending);
            Items = pending.Take(NAMED).Select(x => new UnsavedItem(x.Kind, x.Name, x.Place)).ToList();
            More = AndMore(pending);
        });
    }

    /// <summary>Stories first, so that a new one exists before anything that belongs to it.</summary>
    private List<Pending> Everything()
    {
        if (_catalog is null || _drafts is null || _canvas is null)
            return [];

        // Only what hangs off a loaded story is counted, so nothing is left over from a deleted one.
        var drafts = _drafts.LoadedDrafts.ToList();

        return
        [
            .. _catalog.Catalog.Where(x => x.HasChanges).Select(PendingStory),
            .. drafts.Where(x => x.Draft.HasChanges).Select(x => PendingDraft(x.Story, x.Draft)),
            .. drafts.SelectMany(x => _canvas.ScenesOf(x.Draft)
                .Where(scene => scene.HasChanges)
                .Select(scene => PendingScene(scene, $"{NameOf(x.Story)}, {x.Draft.DisplayName}"))),
            .. drafts.SelectMany(x => _canvas.CharactersOf(x.Draft)
                .Where(character => character.HasChanges)
                .Select(character => PendingCharacter(character, $"{NameOf(x.Story)}, {x.Draft.DisplayName}"))),
            .. drafts.SelectMany(x => _canvas.ChaptersOf(x.Draft)
                .Where(chapter => chapter.HasChanges)
                .Select(chapter => PendingChapter(chapter, $"{NameOf(x.Story)}, {x.Draft.DisplayName}")))
        ];
    }

    private static string NameOf(StoryDto story) => string.IsNullOrWhiteSpace(story.Name) ? "(new story)" : story.Name;

    private Pending PendingStory(StoryDto story) => new(
        "Story",
        NameOf(story),
        null,
        story.HasErrors,
        async () =>
        {
            var result = await storyService.SaveItem(story);
            if (result.Succeeded)
                await page.SendMessage(this, AppMessageConstants.ITEM_SAVED, story);

            return result;
        },
        // A story never saved has nothing to go back to, so it goes altogether.
        () => story.IsNew ? page.SendMessage(this, MessageConstants.ITEM_DELETED, story) : story.RollBackChaneges());

    private Pending PendingDraft(StoryDto story, DraftDto draft) =>
        new("Draft", draft.DisplayName, NameOf(story), draft.HasErrors,
            () => draftService.SaveItem(draft), draft.RollBackChaneges);

    private Pending PendingScene(SceneDto scene, string place) =>
        new("Scene", scene.DisplayName, place, scene.HasErrors, () => sceneService.SaveItem(scene), () =>
        {
            if (!scene.IsNew)
                return scene.RollBackChaneges();

            _canvas?.Forget(scene);
            return Task.CompletedTask;
        });

    private Pending PendingCharacter(CharacterDto character, string place) =>
        new("Character", character.DisplayName, place, character.HasErrors, () => characterService.SaveItem(character), () =>
        {
            if (!character.IsNew)
                return character.RollBackChaneges();

            _characters?.Forget(character);
            return Task.CompletedTask;
        });

    private Pending PendingChapter(ChapterDto chapter, string place) =>
        new("Chapter", chapter.DisplayName, place, chapter.HasErrors, () => chapterService.SaveItem(chapter), () =>
        {
            if (!chapter.IsNew)
                return chapter.RollBackChaneges();

            _chapters?.Forget(chapter);
            return Task.CompletedTask;
        });

    private static string Describe(IReadOnlyCollection<Pending> pending)
    {
        if (pending.Count == 0)
            return string.Empty;

        return $"{Count(pending)} {(pending.Count == 1 ? "has" : "have")} unsaved changes";
    }

    /// <summary>"1 scene and 2 chapters".</summary>
    private static string Count(IReadOnlyCollection<Pending> pending)
    {
        var parts = pending
            .GroupBy(x => x.Kind)
            .Select(x => x.Count() == 1
                ? $"1 {x.Key.ToLowerInvariant()}"
                : $"{x.Count()} {(x.Key == "Story" ? "stories" : x.Key.ToLowerInvariant() + "s")}")
            .ToList();

        return parts.Count switch
        {
            0 => string.Empty,
            1 => parts[0],
            _ => $"{string.Join(", ", parts[..^1])} and {parts[^1]}"
        };
    }

    [RelayCommand]
    private async Task SaveAll()
    {
        var pending = Everything();
        if (await Save(pending))
        {
            notificationManager.ShowSaved(
                "All saved",
                pending.Count == 1 ? "Your change is safely stored." : $"All {pending.Count} changes are safely stored.");
        }
    }

    /// <summary>Puts everything back as it was last saved. There is no undoing this, so it asks first.</summary>
    [RelayCommand]
    private async Task DiscardAll()
    {
        var pending = Everything();
        if (pending.Count == 0)
            return;

        var answer = await Ask(
            $"{Describe(pending)}.{Environment.NewLine}{Environment.NewLine}{Listed(pending)}",
            "Discarding puts them back as they were last saved. Anything never saved is removed.",
            save: string.Empty, skip: "Discard all", skipLoses: true);
        if (answer != Answer.Skip)
            return;

        // Cards and drafts before the stories they are in.
        foreach (var item in Enumerable.Reverse(pending))
            await item.Discard();

        Recount();
        notificationManager.Show(new Notification(
            "Changes discarded",
            "Everything is as it was last saved.",
            NotificationType.Information));
    }

    /// <summary>The first few unsaved things, for a question.</summary>
    private static string Listed(IReadOnlyCollection<Pending> pending)
    {
        var lines = pending.Take(NAMED).Select(x => x.Line).ToList();
        if (pending.Count > NAMED)
            lines.Add(AndMore(pending));

        return string.Join(Environment.NewLine, lines);
    }

    private static string AndMore(IReadOnlyCollection<Pending> pending) =>
        pending.Count > NAMED ? $"and {pending.Count - NAMED} more" : string.Empty;

    /// <summary>Saves what it can. What it cannot stays marked, and is named in a warning.</summary>
    private async Task<bool> Save(IReadOnlyCollection<Pending> pending)
    {
        var failures = new List<string>();
        foreach (var item in pending)
        {
            if (item.HasErrors)
            {
                failures.Add($"{item.Kind} {item.Name} needs attention.");
                continue;
            }

            var result = await item.Save();
            if (!result.Succeeded)
                failures.Add($"{item.Kind} {item.Name}: {result.Reason}");
        }

        Recount();

        if (failures.Count == 0)
            return true;

        notificationManager.Show(new Notification(
            "Not everything was saved",
            string.Join(Environment.NewLine, failures),
            NotificationType.Warning));
        return false;
    }

    /// <summary>Something would be lost if the page's contents were thrown away now.</summary>
    public bool AnythingPending => Everything().Count > 0;

    /// <summary>False means stay open.</summary>
    public Task<bool> SettleBeforeClosing() => SettleEverything("close");

    /// <summary>False means do not reload.</summary>
    public Task<bool> SettleBeforeReloading() => SettleEverything("reload");

    /// <summary>For an action that throws away everything unsaved.</summary>
    private async Task<bool> SettleEverything(string action)
    {
        var pending = Everything();
        if (pending.Count == 0)
            return true;

        var capitalised = char.ToUpperInvariant(action[0]) + action[1..];
        return await Settle(
            pending,
            $"{Describe(pending)}.{Environment.NewLine}{Environment.NewLine}{Listed(pending)}",
            $"If you {action} without saving, these changes are lost.",
            $"Save all and {action}",
            $"{capitalised} without saving",
            skipLoses: true);
    }

    /// <summary>Asks, then saves if that was the answer. True means carry on.</summary>
    private async Task<bool> Settle(
        IReadOnlyCollection<Pending> pending, string what, string consequence, string save, string skip, bool skipLoses)
    {
        return await Ask(what, consequence, save, skip, skipLoses) switch
        {
            Answer.Save => await Save(pending),
            Answer.Skip => true,
            _ => false
        };
    }

    private async Task<Answer> Ask(string what, string consequence, string save, string skip, bool skipLoses)
    {
        // One question at a time.
        if (_answer is not null)
            return Answer.Cancel;

        Question = $"{what}{Environment.NewLine}{Environment.NewLine}{consequence}";
        SaveLabel = save;
        SkipLabel = skip;
        SkipLoses = skipLoses;

        _answer = new TaskCompletionSource<Answer>();
        IsAsking = true;
        var answer = await _answer.Task;
        IsAsking = false;
        _answer = null;

        return answer;
    }

    [RelayCommand]
    private void AnswerSave() => _answer?.TrySetResult(Answer.Save);

    [RelayCommand]
    private void AnswerSkip() => _answer?.TrySetResult(Answer.Skip);

    [RelayCommand]
    private void AnswerCancel() => _answer?.TrySetResult(Answer.Cancel);
}

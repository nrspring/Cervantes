using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Interfaces;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.Catalog;
using Cervantes.App.Sections.Stories.Chapters;
using Cervantes.App.Sections.Stories.Characters;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Notes;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Stories.Dto;
using Cervantes.Services.Stories.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Unsaved;

/// <summary>
/// Saves as the user writes: whatever is changed is stored once they pause, or every little while if they do not.
/// What cannot be saved yet, such as a card with no name, waits, and is named at the top of the page with "Discard all"
/// beside it; it is asked about before reloading the library or closing the app.
/// </summary>
public partial class UnsavedViewModel(
    PageViewModel page,
    INotificationManager notificationManager,
    IStoryService storyService,
    IDraftService draftService,
    ISceneService sceneService,
    ICharacterService characterService,
    IChapterService chapterService,
    INoteService noteService) : ObservableObject
{
    private enum Answer { Cancel, Skip, Save }

    /// <summary>How many unsaved things are named before the rest are only counted.</summary>
    private const int NAMED = 8;

    /// <summary>A pause in the writing this long, and it is saved.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

    /// <summary>Writing on without a pause is still saved this often.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The fields the user writes in, across stories, drafts and cards. Saving sets others (ids, timestamps), which must
    /// not ask for another save. A field added to any of them belongs here too, or it is saved only along with another.
    /// </summary>
    private static readonly HashSet<string> Written =
        [
            "Name", "Description", "Status", "Image", "IsSpellCheckOff", "PhysicalDescription", "SpeakingStyle", "Mannerisms",
            "Arc", "Miscellaneous", "Text"
        ];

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
    private NotesViewModel? _notes;
    private TaskCompletionSource<Answer>? _answer;
    private bool _recountQueued;

    // Changed since their last save began. A change made while it was being saved comes after the snapshot that was
    // stored, though the saved item no longer counts it as a change, so it is saved again from here.
    private readonly HashSet<object> _dirty = new(ReferenceEqualityComparer.Instance);
    private readonly SemaphoreSlim _saving = new(1, 1);
    private DispatcherTimer? _timer;
    private DateTime _firstChange;
    private DateTime _lastChange;
    private string? _lastFailure;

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
        ChaptersViewModel chapters, NotesViewModel notes)
    {
        _catalog = catalog;
        _drafts = drafts;
        _canvas = canvas;
        _characters = characters;
        _chapters = chapters;
        _notes = notes;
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
        // Only what the user writes: a save sets the item's timestamps, which briefly count as a change, and must not
        // ask for another save.
        if (sender is not null && Written.Contains(e.PropertyName ?? string.Empty))
            Changed(sender);

        if (e.PropertyName is "HasChanges" or "HasErrors" or "Name")
            Recount();
    }

    private void Changed(object item)
    {
        _dirty.Add(item);
        _lastChange = DateTime.UtcNow;

        if (_timer is { IsEnabled: true })
            return;

        _firstChange = _lastChange;
        _timer ??= CreateTimer();
        _timer.Start();
    }

    private DispatcherTimer CreateTimer()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        timer.Tick += (_, _) =>
        {
            var now = DateTime.UtcNow;
            if (now - _lastChange >= Quiet || now - _firstChange >= LongestWait)
                _ = SaveNow();
        };
        return timer;
    }

    /// <summary>
    /// Stores everything that has changed and can be saved, without waiting for a pause. What cannot be saved is left
    /// as it is. A refusal from the database is shown once, not at every pause.
    /// </summary>
    public async Task SaveNow()
    {
        _timer?.Stop();
        await _saving.WaitAsync();
        try
        {
            var pending = Everything().Where(x => !x.HasErrors).ToList();
            _dirty.Clear();

            var failures = new List<string>();
            foreach (var item in pending)
            {
                var result = await item.Save();
                if (!result.Succeeded)
                    failures.Add($"{item.Kind} {item.Name}: {result.Reason}");
            }

            var failure = failures.Count == 0 ? null : string.Join(Environment.NewLine, failures);
            if (failure is not null && failure != _lastFailure)
                notificationManager.Show(new Notification("Not everything was saved", failure, NotificationType.Warning));
            _lastFailure = failure;
        }
        finally
        {
            _saving.Release();
            Recount();
        }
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
            var pending = Everything().Where(x => x.HasErrors).ToList();

            HasUnsaved = pending.Count > 0;
            Summary = Describe(pending);
            Counts = Count(pending);
            Items = pending.Take(NAMED).Select(x => new UnsavedItem(x.Kind, x.Name, x.Place)).ToList();
            More = AndMore(pending);
        });
    }

    /// <summary>
    /// Everything changed and not yet stored, waiting to be saved or unable to be. Stories first, so that a new one
    /// exists before anything that belongs to it. A new card or story with nothing in it is not counted: closing it
    /// drops it.
    /// </summary>
    private List<Pending> Everything()
    {
        if (_catalog is null || _drafts is null || _canvas is null)
            return [];

        // Only what hangs off a loaded story is counted, so nothing is left over from a deleted one.
        var drafts = _drafts.LoadedDrafts.ToList();

        return
        [
            .. _catalog.Catalog.Where(x => Needs(x) && !(x.IsNew && IsBlank(x))).Select(PendingStory),
            .. drafts.Where(x => Needs(x.Draft)).Select(x => PendingDraft(x.Story, x.Draft)),
            .. drafts.SelectMany(x => _canvas.ScenesOf(x.Draft)
                .Where(scene => Needs(scene) && !(scene.IsNew && scene.IsBlank))
                .Select(scene => PendingScene(scene, $"{NameOf(x.Story)}, {x.Draft.DisplayName}"))),
            .. drafts.SelectMany(x => _canvas.CharactersOf(x.Draft)
                .Where(character => Needs(character) && !(character.IsNew && character.IsBlank))
                .Select(character => PendingCharacter(character, $"{NameOf(x.Story)}, {x.Draft.DisplayName}"))),
            .. drafts.SelectMany(x => _canvas.ChaptersOf(x.Draft)
                .Where(chapter => Needs(chapter) && !(chapter.IsNew && chapter.IsBlank))
                .Select(chapter => PendingChapter(chapter, $"{NameOf(x.Story)}, {x.Draft.DisplayName}"))),
            .. drafts.SelectMany(x => _canvas.NotesOf(x.Draft)
                .Where(note => Needs(note) && !(note.IsNew && note.IsBlank))
                .Select(note => PendingNote(note, $"{NameOf(x.Story)}, {x.Draft.DisplayName}")))
        ];
    }

    private bool Needs(IDtoBase item) => item.HasChanges || _dirty.Contains(item);

    private static bool IsBlank(StoryDto story) =>
        story.Image is null && string.IsNullOrWhiteSpace(story.Name) && string.IsNullOrWhiteSpace(story.Description);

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

    private Pending PendingNote(NoteDto note, string place) =>
        new("Note", note.DisplayName, place, note.HasErrors, () => noteService.SaveItem(note), () =>
        {
            if (!note.IsNew)
                return note.RollBackChaneges();

            _notes?.Forget(note);
            return Task.CompletedTask;
        });

    private static string Describe(IReadOnlyCollection<Pending> pending)
    {
        if (pending.Count == 0)
            return string.Empty;

        return $"{Count(pending)} can't be saved yet";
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

    /// <summary>
    /// Puts what cannot be saved back as it was last saved. There is no undoing this, so it asks first. Anything that can
    /// be saved is saved first rather than lost.
    /// </summary>
    [RelayCommand]
    private async Task DiscardAll()
    {
        await SaveNow();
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

    /// <summary>Something would be lost if the page's contents were thrown away now.</summary>
    public bool AnythingPending => Everything().Count > 0;

    /// <summary>False means stay open.</summary>
    public Task<bool> SettleBeforeClosing() => SettleEverything("close");

    /// <summary>False means do not reload.</summary>
    public Task<bool> SettleBeforeReloading() => SettleEverything("reload");

    /// <summary>
    /// For an action that throws away everything unsaved: saves what can be, and asks about what cannot. True means
    /// carry on.
    /// </summary>
    private async Task<bool> SettleEverything(string action)
    {
        await SaveNow();
        var pending = Everything();
        if (pending.Count == 0)
            return true;

        var capitalised = char.ToUpperInvariant(action[0]) + action[1..];
        return await Ask(
            $"{Describe(pending)}.{Environment.NewLine}{Environment.NewLine}{Listed(pending)}",
            $"Each needs attention before it can be saved. If you {action} now, these changes are lost.",
            save: string.Empty,
            skip: $"{capitalised} without them",
            skipLoses: true) == Answer.Skip;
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

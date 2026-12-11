using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.LookBack;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Data.Entities;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Chapters;

/// <summary>
/// The chapter (<c>CurrentItem</c>) whose window is up. The cards themselves, and their arrows, are the canvas's.
/// </summary>
public partial class ChaptersViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    IChapterService chapterService,
    StoryCanvasViewModel canvas)
    : EditPanelViewModelBase<ChapterDto, Chapter>(parent, notificationManager)
{
    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    /// <summary>The scenes with an arrow to the chapter, in the order they lie on the canvas.</summary>
    [ObservableProperty]
    private IReadOnlyList<SceneDto> attachedScenes = [];

    /// <summary>The characters with an arrow to any of those scenes, by name.</summary>
    [ObservableProperty]
    private IReadOnlyList<ChapterCharacter> attachedCharacters = [];

    /// <summary>The notes with an arrow to the chapter, by name.</summary>
    [ObservableProperty]
    private IReadOnlyList<NoteDto> attachedNotes = [];

    /// <summary>The chapter with an arrow to this one, if any.</summary>
    [ObservableProperty]
    private ChapterDto? previousChapter;

    /// <summary>The chapter this one has an arrow to, if any.</summary>
    [ObservableProperty]
    private ChapterDto? nextChapter;

    private LookBackViewModel? _lookBack;

    /// <summary>What the window is showing: the chapter, or its version in another draft.</summary>
    public LookBackViewModel LookBack => _lookBack ??= canvas.CreateLookBack();

    public override Task Initialize()
    {
        // The list beside the sheet belongs to whichever version is on it.
        LookBack.PropertyChanged += (_, e) =>
        {
            // Going and coming back, one of these changes after the other.
            if (e.PropertyName is nameof(LookBackViewModel.Shown) or nameof(LookBackViewModel.IsLookingBack))
                ReadArrows();
        };

        return base.Initialize();
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // A half-answered "delete?" must not be waiting for the next chapter, nor an arrow stay picked behind its window.
        if (e.PropertyName == nameof(CurrentItem))
        {
            IsConfirmingDelete = false;
            if (CurrentItem is not null)
                canvas.SelectedArrow = null;
            _ = LookBack.Open(CurrentItem);
        }
    }

    // Read as the window opens, turns to another chapter or looks at another draft: arrows cannot be drawn or removed
    // behind it.
    private void ReadArrows()
    {
        var shown = LookBack.Shown;
        IReadOnlyList<ArrowViewModel> arrows = LookBack.IsLookingBack ? LookBack.ShownArrows : canvas.Arrows;

        // Pages are turned in the current draft only.
        PreviousChapter = LookBack.IsLookingBack ? null : FirstChapter(arrows.Where(x => x.To == shown).Select(x => x.From));
        NextChapter = LookBack.IsLookingBack ? null : FirstChapter(arrows.Where(x => x.From == shown).Select(x => x.To));

        var scenes = arrows
            .Where(x => x.To == shown)
            .Select(x => x.From)
            .OfType<SceneDto>()
            .OrderBy(x => x.Top)
            .ThenBy(x => x.Left)
            .ToList();

        AttachedScenes = scenes;
        AttachedNotes = arrows
            .Where(x => x.To == shown)
            .Select(x => x.From)
            .OfType<NoteDto>()
            .OrderBy(x => x.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        AttachedCharacters = arrows
            .Where(x => x.From is CharacterDto && x.To is SceneDto scene && scenes.Contains(scene))
            .GroupBy(x => (CharacterDto)x.From, x => (SceneDto)x.To)
            .Select(x => new ChapterCharacter(x.Key, string.Join(", ", scenes.Intersect(x).Select(s => s.DisplayName))))
            .OrderBy(x => x.Character.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    // Arrows can fork or join: of several, the one that comes first on the canvas, top to bottom.
    private static ChapterDto? FirstChapter(IEnumerable<ICanvasCard> cards) =>
        cards.OfType<ChapterDto>().OrderBy(x => x.Top).ThenBy(x => x.Left).FirstOrDefault();

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await base.SendMessage(parent, message, data);

        // Another draft's canvas is coming up.
        if (parent != this && message == AppMessageConstants.DRAFT_CHOSEN)
            CurrentItem = null;
    }

    /// <summary>Puts a blank card on the canvas and opens it.</summary>
    [RelayCommand]
    private async Task AddChapter()
    {
        if (await canvas.AddChapterCard() is { } chapter)
            CurrentItem = chapter;
    }

    [RelayCommand]
    private void OpenChapter(ChapterDto chapter) => CurrentItem = chapter;

    /// <summary>
    /// Closes the window. What was written is saved by itself; if it cannot be yet, it waits on the card, which is marked.
    /// A new card that nothing was typed into is dropped.
    /// </summary>
    [RelayCommand]
    private void CloseChapter()
    {
        var chapter = CurrentItem;
        CurrentItem = null;

        if (chapter is { IsNew: true, IsBlank: true })
            canvas.Forget(chapter);
    }

    /// <summary>Takes away a never-saved chapter, closing its window if that is up.</summary>
    public void Forget(ChapterDto chapter)
    {
        if (CurrentItem == chapter)
            CurrentItem = null;

        canvas.Forget(chapter);
    }

    public override async Task SaveItem()
    {
        var chapter = CurrentItem;
        if (chapter is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await chapterService.SaveItem(chapter);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save chapter", result.Reason ?? "The chapter could not be saved.");
                return;
            }

            NotificationManager.ShowSaved("Chapter saved", $"“{chapter.DisplayName}” is safely bound.");
            CurrentItem = null;
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task Delete()
    {
        var chapter = CurrentItem;
        if (chapter is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await chapterService.DeleteChapter(chapter);
            if (!result.Succeeded)
            {
                Warn("Cannot delete chapter", result.Reason ?? "The chapter could not be deleted.");
                return;
            }

            Forget(chapter);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

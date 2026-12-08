using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.Support.Constants;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Data.Entities;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The canvas: the chosen draft's scene cards, the arrows showing how one scene leads to another, and the one scene
/// (<c>CurrentItem</c>) whose window is up.
/// </summary>
public partial class StoryCanvasViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    ISceneService sceneService,
    ISceneLinkService sceneLinkService,
    UnsavedViewModel unsaved)
    : EditPanelViewModelBase<SceneDto, Scene>(parent, notificationManager)
{
    public const double CARD_WIDTH = 180;
    public const double CARD_HEIGHT = 56;
    private const double GAP = 24;
    private const int NEW_CARD_COLUMNS = 4;

    // Kept per draft, like the stories in the library, so unsaved changes survive looking elsewhere.
    private readonly Dictionary<DraftDto, ObservableCollection<SceneDto>> _scenesByDraft = [];
    private readonly Dictionary<DraftDto, ObservableCollection<ArrowViewModel>> _arrowsByDraft = [];
    private DraftDto? _draft;

    [ObservableProperty]
    private ObservableCollection<SceneDto> scenes = [];

    [ObservableProperty]
    private ObservableCollection<ArrowViewModel> arrows = [];

    /// <summary>The arrow that was clicked, which can be removed.</summary>
    [ObservableProperty]
    private ArrowViewModel? selectedArrow;

    /// <summary>A draft is showing, its scenes are loaded, and it has none.</summary>
    [ObservableProperty]
    private bool isEmpty;

    // Big enough to hold every card, so the canvas can be scrolled to any of them.
    [ObservableProperty]
    private double boardWidth;
    [ObservableProperty]
    private double boardHeight;

    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    partial void OnSelectedArrowChanged(ArrowViewModel? oldValue, ArrowViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.IsSelected = false;
        if (newValue is not null)
            newValue.IsSelected = true;
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // A half-answered "delete?" must not be waiting for the next scene, nor an arrow stay picked behind its window.
        if (e.PropertyName == nameof(CurrentItem))
        {
            IsConfirmingDelete = false;
            SelectedArrow = null;
        }
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await base.SendMessage(parent, message, data);

        if (parent == this)
            return;

        switch (message)
        {
            case AppMessageConstants.DRAFT_CHOSEN:
                await ShowDraft(data as DraftDto);
                break;
            case AppMessageConstants.DRAFT_DELETED when data is DraftDto removed:
                _scenesByDraft.Remove(removed);
                _arrowsByDraft.Remove(removed);
                break;
            case MessageConstants.CATALOG_REFRESHED:
                _scenesByDraft.Clear();
                _arrowsByDraft.Clear();
                await ShowDraft(null);
                break;
        }
    }

    private async Task ShowDraft(DraftDto? draft)
    {
        _draft = draft;
        CurrentItem = null;
        SelectedArrow = null;
        Arrows = [];
        Scenes = [];
        Arrange();

        if (draft is null)
            return;

        if (!_scenesByDraft.TryGetValue(draft, out var list))
        {
            var loaded = await sceneService.GetScenes(draft.DraftId, []);
            var links = await sceneLinkService.GetLinks(draft.DraftId);

            // Another load of the same draft may have finished first.
            if (!_scenesByDraft.TryGetValue(draft, out list))
            {
                _scenesByDraft[draft] = list = new(loaded);
                unsaved.Watch(list);

                var byId = loaded.ToDictionary(x => x.SceneId);
                _arrowsByDraft[draft] = new(links.Select(x => new ArrowViewModel(x, byId[x.FromSceneId], byId[x.ToSceneId])));
            }
        }

        // Another draft may have been chosen while this one was loading.
        if (_draft != draft)
            return;

        Scenes = list;
        Arrows = _arrowsByDraft[draft];
        Arrange();
    }

    /// <summary>The draft's scenes, if they have been looked at; only those can have unsaved changes.</summary>
    public IEnumerable<SceneDto> ScenesOf(DraftDto draft) =>
        _scenesByDraft.TryGetValue(draft, out var list) ? list : [];

    /// <summary>Takes away a never-saved scene, on whichever draft it is.</summary>
    public void Forget(SceneDto scene)
    {
        if (CurrentItem == scene)
            CurrentItem = null;

        foreach (var list in _scenesByDraft.Values)
            list.Remove(scene);

        Arrange();
    }

    /// <summary>Puts a blank card in the first free place and opens it.</summary>
    [RelayCommand]
    private async Task AddScene()
    {
        // Not while there is no draft, or its scenes are still loading.
        var draft = _draft;
        if (draft is null || !_scenesByDraft.TryGetValue(draft, out var list) || list != Scenes)
            return;

        var scene = await sceneService.CreateNew(draft.DraftId, []);
        (scene.Left, scene.Top) = FreePlace(list);
        list.Add(scene);
        Arrange();

        if (_draft == draft)
            CurrentItem = scene;
    }

    [RelayCommand]
    private void OpenScene(SceneDto scene) => CurrentItem = scene;

    /// <summary>
    /// Closes the window. Unsaved changes stay on the card, which stays marked. A new card that nothing was typed
    /// into is dropped.
    /// </summary>
    [RelayCommand]
    private void CloseScene()
    {
        var scene = CurrentItem;
        CurrentItem = null;

        if (scene is { IsNew: true, IsBlank: true })
            Remove(scene);
    }

    /// <summary>Called when a card has been dragged to a new place.</summary>
    [RelayCommand]
    private async Task MoveScene(SceneDto scene)
    {
        Arrange();

        var result = await sceneService.SavePosition(scene);
        if (!result.Succeeded)
            Warn("Cannot move scene", result.Reason ?? "The new position could not be saved.");
    }

    /// <summary>
    /// Draws an arrow from one scene to another, or moves the one already going that way. Arrows are stored at once,
    /// like a card's place. Only saved scenes can have them.
    /// </summary>
    public async Task Connect(SceneDto from, int fromAnchor, SceneDto to, int toAnchor)
    {
        if (from == to || from.IsNew || to.IsNew)
            return;

        // Another draft may be chosen while this is being stored.
        var list = Arrows;
        var (result, link) = await sceneLinkService.Connect(from.SceneId, fromAnchor, to.SceneId, toAnchor);
        if (!result.Succeeded || link is null)
        {
            Warn("Cannot draw arrow", result.Reason ?? "The arrow could not be saved.");
            return;
        }

        if (list.FirstOrDefault(x => x.From == from && x.To == to) is { } replaced)
            Drop(list, replaced);

        list.Add(new ArrowViewModel(link, from, to));
        Arrange();
    }

    [RelayCommand]
    private async Task RemoveArrow()
    {
        var arrow = SelectedArrow;
        if (arrow is null)
            return;

        var list = Arrows;
        SelectedArrow = null;

        var result = await sceneLinkService.Delete(arrow.Link);
        if (!result.Succeeded)
        {
            Warn("Cannot remove arrow", result.Reason ?? "The arrow could not be removed.");
            return;
        }

        Drop(list, arrow);
        Arrange();
    }

    public override async Task SaveItem()
    {
        var scene = CurrentItem;
        if (scene is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await sceneService.SaveItem(scene);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save scene", result.Reason ?? "The scene could not be saved.");
                return;
            }

            NotificationManager.ShowSaved("Scene saved", $"“{scene.DisplayName}” is safely on its card.");
            CurrentItem = null;
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task Cancel()
    {
        var scene = CurrentItem;
        if (scene is null)
            return;

        if (scene.IsNew)
        {
            // A brand-new scene has no saved state to revert to, so discard it.
            CurrentItem = null;
            Remove(scene);
        }
        else
        {
            await scene.RollBackChaneges();
        }
    }

    [RelayCommand]
    private async Task Delete()
    {
        var scene = CurrentItem;
        if (scene is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await sceneService.DeleteScene(scene);
            if (!result.Succeeded)
            {
                Warn("Cannot delete scene", result.Reason ?? "The scene could not be deleted.");
                return;
            }

            CurrentItem = null;
            Remove(scene);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Remove(SceneDto scene)
    {
        // The database deletes a scene's arrows with it.
        foreach (var arrow in Arrows.Where(x => x.From == scene || x.To == scene).ToList())
            Drop(Arrows, arrow);

        Scenes.Remove(scene);
        Arrange();
    }

    private void Drop(ObservableCollection<ArrowViewModel> list, ArrowViewModel arrow)
    {
        if (SelectedArrow == arrow)
            SelectedArrow = null;

        arrow.Detach();
        list.Remove(arrow);
    }

    private void Arrange()
    {
        IsEmpty = _draft is not null && _scenesByDraft.TryGetValue(_draft, out var list) && list == Scenes && list.Count == 0;
        // Room for every card, and for the arrows that bow out beyond them.
        var right = Arrows.Select(x => x.Shape.Extent.Right).DefaultIfEmpty().Max();
        var bottom = Arrows.Select(x => x.Shape.Extent.Bottom).DefaultIfEmpty().Max();
        BoardWidth = Scenes.Count == 0 ? 0 : Math.Max(Scenes.Max(x => x.Left) + CARD_WIDTH, right) + GAP;
        BoardHeight = Scenes.Count == 0 ? 0 : Math.Max(Scenes.Max(x => x.Top) + CARD_HEIGHT, bottom) + GAP;
    }

    /// <summary>The first place, reading left to right then down, where a new card covers no other.</summary>
    private static (double Left, double Top) FreePlace(IReadOnlyCollection<SceneDto> others)
    {
        for (var slot = 0; ; slot++)
        {
            var left = GAP + slot % NEW_CARD_COLUMNS * (CARD_WIDTH + GAP);
            var top = GAP + slot / NEW_CARD_COLUMNS * (CARD_HEIGHT + GAP);

            if (!others.Any(x => Math.Abs(x.Left - left) < CARD_WIDTH && Math.Abs(x.Top - top) < CARD_HEIGHT))
                return (left, top);
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

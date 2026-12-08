using System.Collections.ObjectModel;
using System.Collections.Specialized;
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
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The canvas: the chosen draft's scene and character cards, the arrows between them, and the one scene
/// (<c>CurrentItem</c>) whose window is up. An arrow goes from a scene to the scene that follows it, or from a
/// character to a scene the character is in; never from a scene to a character.
/// </summary>
public partial class StoryCanvasViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    ISceneService sceneService,
    ISceneLinkService sceneLinkService,
    ICharacterService characterService,
    ICharacterLinkService characterLinkService,
    UnsavedViewModel unsaved)
    : EditPanelViewModelBase<SceneDto, Scene>(parent, notificationManager)
{
    public const double CARD_WIDTH = 180;
    public const double CARD_HEIGHT = 56;
    private const double GAP = 24;
    private const int NEW_CARD_COLUMNS = 4;

    /// <summary>Everything on one draft's canvas.</summary>
    private sealed class DraftBoard
    {
        public DraftBoard()
        {
            Mirror(Scenes);
            Mirror(Characters);
        }

        public ObservableCollection<SceneDto> Scenes { get; } = [];
        public ObservableCollection<CharacterDto> Characters { get; } = [];

        /// <summary>The scenes and the characters together, which is what is drawn.</summary>
        public ObservableCollection<ICanvasCard> Cards { get; } = [];

        public ObservableCollection<ArrowViewModel> Arrows { get; } = [];

        private void Mirror<T>(ObservableCollection<T> source) where T : ICanvasCard =>
            source.CollectionChanged += (_, e) =>
            {
                if (e.Action == NotifyCollectionChangedAction.Remove)
                    foreach (var card in e.OldItems!.OfType<T>())
                        Cards.Remove(card);
                else
                    foreach (var card in e.NewItems!.OfType<T>())
                        Cards.Add(card);
            };
    }

    // Kept per draft, like the stories in the library, so unsaved changes survive looking elsewhere.
    private readonly Dictionary<DraftDto, DraftBoard> _boards = [];
    private DraftDto? _draft;

    [ObservableProperty]
    private ObservableCollection<SceneDto> scenes = [];

    [ObservableProperty]
    private ObservableCollection<CharacterDto> characters = [];

    [ObservableProperty]
    private ObservableCollection<ICanvasCard> cards = [];

    [ObservableProperty]
    private ObservableCollection<ArrowViewModel> arrows = [];

    /// <summary>The arrow that was clicked, which can be removed.</summary>
    [ObservableProperty]
    private ArrowViewModel? selectedArrow;

    /// <summary>A draft is showing, it is loaded, and there is nothing on it.</summary>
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
                _boards.Remove(removed);
                break;
            case MessageConstants.CATALOG_REFRESHED:
                _boards.Clear();
                await ShowDraft(null);
                break;
        }
    }

    private async Task ShowDraft(DraftDto? draft)
    {
        _draft = draft;
        CurrentItem = null;
        Show(new DraftBoard());

        if (draft is null)
            return;

        if (!_boards.TryGetValue(draft, out var board))
        {
            var loaded = await Load(draft);

            // Another load of the same draft may have finished first.
            if (!_boards.TryGetValue(draft, out board))
            {
                _boards[draft] = board = loaded;
                unsaved.Watch(board.Scenes);
                unsaved.Watch(board.Characters);
            }
        }

        // Another draft may have been chosen while this one was loading.
        if (_draft != draft)
            return;

        Show(board);
    }

    private async Task<DraftBoard> Load(DraftDto draft)
    {
        var board = new DraftBoard();

        var scenes = await sceneService.GetScenes(draft.DraftId, []);
        var cast = await characterService.GetCharacters(draft.DraftId, []);
        foreach (var scene in scenes)
            board.Scenes.Add(scene);
        foreach (var character in cast)
            board.Characters.Add(character);

        var sceneById = scenes.ToDictionary(x => x.SceneId);
        var characterById = cast.ToDictionary(x => x.CharacterId);

        foreach (var x in await sceneLinkService.GetLinks(draft.DraftId))
        {
            board.Arrows.Add(new ArrowViewModel(
                x.SceneLinkId, sceneById[x.FromSceneId], x.FromAnchor, sceneById[x.ToSceneId], x.ToAnchor));
        }

        foreach (var x in await characterLinkService.GetLinks(draft.DraftId))
        {
            board.Arrows.Add(new ArrowViewModel(
                x.CharacterLinkId, characterById[x.CharacterId], x.FromAnchor, sceneById[x.SceneId], x.ToAnchor));
        }

        return board;
    }

    private void Show(DraftBoard board)
    {
        SelectedArrow = null;
        Arrows = board.Arrows;
        Scenes = board.Scenes;
        Characters = board.Characters;
        Cards = board.Cards;
        Arrange();
    }

    /// <summary>The draft's board, once it is the one on show and loaded.</summary>
    private DraftBoard? ShownBoard =>
        _draft is not null && _boards.TryGetValue(_draft, out var board) && board.Cards == Cards ? board : null;

    /// <summary>The draft's scenes, if they have been looked at; only those can have unsaved changes.</summary>
    public IEnumerable<SceneDto> ScenesOf(DraftDto draft) =>
        _boards.TryGetValue(draft, out var board) ? board.Scenes : [];

    /// <summary>The draft's characters, likewise.</summary>
    public IEnumerable<CharacterDto> CharactersOf(DraftDto draft) =>
        _boards.TryGetValue(draft, out var board) ? board.Characters : [];

    /// <summary>Takes away a card, on whichever draft it is, with the arrows that touch it.</summary>
    public void Forget(ICanvasCard card)
    {
        if (ReferenceEquals(CurrentItem, card))
            CurrentItem = null;

        foreach (var board in _boards.Values)
        {
            // The database deletes a card's arrows with it.
            foreach (var arrow in board.Arrows.Where(x => x.From == card || x.To == card).ToList())
                Drop(board.Arrows, arrow);

            if (card is SceneDto scene)
                board.Scenes.Remove(scene);
            else if (card is CharacterDto character)
                board.Characters.Remove(character);
        }

        Arrange();
    }

    /// <summary>Puts a blank card in the first free place and opens it.</summary>
    [RelayCommand]
    private async Task AddScene()
    {
        // Not while there is no draft, or it is still loading.
        var draft = _draft;
        var board = ShownBoard;
        if (draft is null || board is null)
            return;

        var scene = await sceneService.CreateNew(draft.DraftId, []);
        (scene.Left, scene.Top) = FreePlace(board.Cards);
        board.Scenes.Add(scene);
        Arrange();

        if (_draft == draft)
            CurrentItem = scene;
    }

    /// <summary>
    /// A blank character's card in the first free place, for its window to open. Null if there is no draft to put it
    /// on, or another was chosen meanwhile.
    /// </summary>
    public async Task<CharacterDto?> AddCharacterCard()
    {
        var draft = _draft;
        var board = ShownBoard;
        if (draft is null || board is null)
            return null;

        var character = await characterService.CreateNew(draft.DraftId, []);
        (character.Left, character.Top) = FreePlace(board.Cards);
        board.Characters.Add(character);
        Arrange();

        return _draft == draft ? character : null;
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
            Forget(scene);
    }

    /// <summary>Called when a card has been dragged to a new place.</summary>
    [RelayCommand]
    private async Task MoveCard(ICanvasCard card)
    {
        Arrange();

        var result = card switch
        {
            SceneDto scene => await sceneService.SavePosition(scene),
            CharacterDto character => await characterService.SavePosition(character),
            _ => OperationResult.Success()
        };
        if (!result.Succeeded)
            Warn("Cannot move card", result.Reason ?? "The new position could not be saved.");
    }

    /// <summary>
    /// Draws an arrow from a scene or a character to a scene, or moves the one already joining them that way. Arrows
    /// are stored at once, like a card's place. Only saved cards can have them, and none ends on a character.
    /// </summary>
    public async Task Connect(ICanvasCard from, int fromAnchor, ICanvasCard to, int toAnchor)
    {
        if (to is not SceneDto target || from == to || from.IsNew || to.IsNew)
            return;

        // Another draft may be chosen while this is being stored.
        var list = Arrows;

        OperationResult result;
        int? linkId;
        switch (from)
        {
            case SceneDto scene:
                var (sceneResult, sceneLink) = await sceneLinkService.Connect(scene.SceneId, fromAnchor, target.SceneId, toAnchor);
                (result, linkId) = (sceneResult, sceneLink?.SceneLinkId);
                break;
            case CharacterDto character:
                var (castResult, castLink) = await characterLinkService.Connect(character.CharacterId, fromAnchor, target.SceneId, toAnchor);
                (result, linkId) = (castResult, castLink?.CharacterLinkId);
                break;
            default:
                return;
        }

        if (!result.Succeeded || linkId is null)
        {
            Warn("Cannot draw arrow", result.Reason ?? "The arrow could not be saved.");
            return;
        }

        if (list.FirstOrDefault(x => x.From == from && x.To == to) is { } replaced)
            Drop(list, replaced);

        list.Add(new ArrowViewModel(linkId.Value, from, fromAnchor, to, toAnchor));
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

        var result = arrow.IsFromCharacter
            ? await characterLinkService.Delete(arrow.LinkId)
            : await sceneLinkService.Delete(arrow.LinkId);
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
            Forget(scene);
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
            Forget(scene);
        }
        finally
        {
            IsSpinning = false;
        }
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
        IsEmpty = ShownBoard is { Cards.Count: 0 };

        // Room for every card, and for the arrows that bow out beyond them.
        var right = Arrows.Select(x => x.Shape.Extent.Right).DefaultIfEmpty().Max();
        var bottom = Arrows.Select(x => x.Shape.Extent.Bottom).DefaultIfEmpty().Max();
        BoardWidth = Cards.Count == 0 ? 0 : Math.Max(Cards.Max(x => x.Left) + CARD_WIDTH, right) + GAP;
        BoardHeight = Cards.Count == 0 ? 0 : Math.Max(Cards.Max(x => x.Top) + CARD_HEIGHT, bottom) + GAP;
    }

    /// <summary>The first place, reading left to right then down, where a new card covers no other.</summary>
    private static (double Left, double Top) FreePlace(IReadOnlyCollection<ICanvasCard> others)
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

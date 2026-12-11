using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.Support.Constants;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.LookBack;
using Cervantes.App.Sections.Stories.Unsaved;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Data.Entities;
using Cervantes.Services.Chapters;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Notes.Interfaces;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The canvas: the chosen draft's scene, character and chapter cards, the arrows between them, and the one scene
/// (<c>CurrentItem</c>) whose window is up. Which cards an arrow can join, and which way, is <see cref="CanJoin"/>.
/// </summary>
public partial class StoryCanvasViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    ISceneService sceneService,
    ISceneLinkService sceneLinkService,
    ICharacterService characterService,
    ICharacterLinkService characterLinkService,
    IChapterService chapterService,
    IChapterLinkService chapterLinkService,
    ISceneChapterLinkService sceneChapterLinkService,
    INoteService noteService,
    INoteLinkService noteLinkService,
    IStartNodeService startNodeService,
    DraftsViewModel drafts,
    UnsavedViewModel unsaved)
    : EditPanelViewModelBase<SceneDto, Scene>(parent, notificationManager)
{
    public const double CARD_WIDTH = ICanvasCard.MIN_WIDTH;
    public const double CARD_HEIGHT = ICanvasCard.MIN_HEIGHT;
    private const double GAP = 24;
    private const int NEW_CARD_COLUMNS = 4;

    // How many cards away from the last of its kind a new one is looked for before it is put in the first free place.
    private const int NEAR_REACH = 5;

    /// <summary>Everything on one draft's canvas.</summary>
    private sealed class DraftBoard
    {
        public DraftBoard()
        {
            Mirror(Scenes);
            Mirror(Characters);
            Mirror(Chapters);
            Mirror(Notes);
        }

        public ObservableCollection<SceneDto> Scenes { get; } = [];
        public ObservableCollection<CharacterDto> Characters { get; } = [];
        public ObservableCollection<ChapterDto> Chapters { get; } = [];
        public ObservableCollection<NoteDto> Notes { get; } = [];

        /// <summary>The scenes, characters and chapters together with the Start card, which is what is drawn.</summary>
        public ObservableCollection<ICanvasCard> Cards { get; } = [];

        public ObservableCollection<ArrowViewModel> Arrows { get; } = [];

        /// <summary>The scene, character and chapter that was last added or put somewhere, which the next of its kind goes near.</summary>
        public Dictionary<Type, ICanvasCard> LastPlaced { get; } = [];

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
    private LookBackViewModel? _lookBack;

    /// <summary>What the scene window is showing: the scene, or its version in another draft.</summary>
    public LookBackViewModel LookBack => _lookBack ??= CreateLookBack();

    [ObservableProperty]
    private ObservableCollection<SceneDto> scenes = [];

    [ObservableProperty]
    private ObservableCollection<CharacterDto> characters = [];

    [ObservableProperty]
    private ObservableCollection<ChapterDto> chapters = [];

    [ObservableProperty]
    private ObservableCollection<NoteDto> notes = [];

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
            _ = LookBack.Open(CurrentItem);
        }
    }

    /// <summary>For a card window, the way to its card's versions in other drafts.</summary>
    public LookBackViewModel CreateLookBack() => new(drafts, this);

    /// <summary>The card's versions in the story's drafts, as draft id to card id.</summary>
    public Task<Dictionary<int, int>> VersionsOf(ICanvasCard card) => card switch
    {
        SceneDto scene => sceneService.GetVersions(scene.SceneId),
        CharacterDto character => characterService.GetVersions(character.CharacterId),
        ChapterDto chapter => chapterService.GetVersions(chapter.ChapterId),
        _ => Task.FromResult(new Dictionary<int, int>())
    };

    /// <summary>The card's own id, which is unique among cards of its kind.</summary>
    public static int IdOf(ICanvasCard card) => card switch
    {
        SceneDto scene => scene.SceneId,
        CharacterDto character => character.CharacterId,
        ChapterDto chapter => chapter.ChapterId,
        NoteDto note => note.NoteId,
        _ => 0
    };

    /// <summary>
    /// A fresh copy of what is stored of a draft, to be read: it is not the canvas's own, and nothing done to it is
    /// saved.
    /// </summary>
    public async Task<(IReadOnlyList<ICanvasCard> Cards, IReadOnlyList<ArrowViewModel> Arrows)> ReadDraft(DraftDto draft)
    {
        var board = await Load(draft);
        return (board.Cards, board.Arrows);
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
            await AddStart(loaded, draft.DraftId);

            // Another load of the same draft may have finished first.
            if (!_boards.TryGetValue(draft, out board))
            {
                _boards[draft] = board = loaded;
                unsaved.Watch(board.Scenes);
                unsaved.Watch(board.Characters);
                unsaved.Watch(board.Chapters);
                unsaved.Watch(board.Notes);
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
        var book = await chapterService.GetChapters(draft.DraftId, []);
        foreach (var chapter in book)
            board.Chapters.Add(chapter);
        var jotted = await noteService.GetNotes(draft.DraftId, []);
        foreach (var note in jotted)
            board.Notes.Add(note);

        var sceneById = scenes.ToDictionary(x => x.SceneId);
        var characterById = cast.ToDictionary(x => x.CharacterId);
        var chapterById = book.ToDictionary(x => x.ChapterId);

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

        foreach (var x in await sceneChapterLinkService.GetLinks(draft.DraftId))
        {
            board.Arrows.Add(new ArrowViewModel(
                x.SceneChapterLinkId, sceneById[x.SceneId], x.FromAnchor, chapterById[x.ChapterId], x.ToAnchor));
        }

        foreach (var x in await chapterLinkService.GetLinks(draft.DraftId))
        {
            board.Arrows.Add(new ArrowViewModel(
                x.ChapterLinkId, chapterById[x.FromChapterId], x.FromAnchor, chapterById[x.ToChapterId], x.ToAnchor));
        }

        var noteById = jotted.ToDictionary(x => x.NoteId);
        foreach (var x in await noteLinkService.GetLinks(draft.DraftId))
        {
            ICanvasCard target = x.Target switch
            {
                NoteTarget.Scene => sceneById[x.TargetId],
                NoteTarget.Character => characterById[x.TargetId],
                _ => chapterById[x.TargetId]
            };
            board.Arrows.Add(new ArrowViewModel(x.NoteLinkId, noteById[x.NoteId], x.FromAnchor, target, x.ToAnchor));
        }

        return board;
    }

    private void Show(DraftBoard board)
    {
        SelectedArrow = null;
        Arrows = board.Arrows;
        Scenes = board.Scenes;
        Characters = board.Characters;
        Chapters = board.Chapters;
        Notes = board.Notes;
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

    /// <summary>The draft's chapters, likewise.</summary>
    public IEnumerable<ChapterDto> ChaptersOf(DraftDto draft) =>
        _boards.TryGetValue(draft, out var board) ? board.Chapters : [];

    /// <summary>The draft's notes, likewise.</summary>
    public IEnumerable<NoteDto> NotesOf(DraftDto draft) =>
        _boards.TryGetValue(draft, out var board) ? board.Notes : [];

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
            else if (card is ChapterDto chapter)
                board.Chapters.Remove(chapter);
            else if (card is NoteDto note)
                board.Notes.Remove(note);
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
        (scene.Left, scene.Top) = PlaceNear(board, board.Scenes);
        board.Scenes.Add(scene);
        board.LastPlaced[typeof(SceneDto)] = scene;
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
        (character.Left, character.Top) = PlaceNear(board, board.Characters);
        board.Characters.Add(character);
        board.LastPlaced[typeof(CharacterDto)] = character;
        Arrange();

        return _draft == draft ? character : null;
    }

    /// <summary>A blank chapter's card, likewise.</summary>
    public async Task<ChapterDto?> AddChapterCard()
    {
        var draft = _draft;
        var board = ShownBoard;
        if (draft is null || board is null)
            return null;

        var chapter = await chapterService.CreateNew(draft.DraftId, []);
        (chapter.Left, chapter.Top) = PlaceNear(board, board.Chapters);
        board.Chapters.Add(chapter);
        board.LastPlaced[typeof(ChapterDto)] = chapter;
        Arrange();

        return _draft == draft ? chapter : null;
    }

    /// <summary>A blank note's card, likewise, for its window to open.</summary>
    public async Task<NoteDto?> AddNoteCard()
    {
        var draft = _draft;
        var board = ShownBoard;
        if (draft is null || board is null)
            return null;

        var note = await noteService.CreateNew(draft.DraftId, []);
        (note.Left, note.Top) = PlaceNear(board, board.Notes);
        board.Notes.Add(note);
        board.LastPlaced[typeof(NoteDto)] = note;
        Arrange();

        return _draft == draft ? note : null;
    }

    [RelayCommand]
    private void OpenScene(SceneDto scene) => CurrentItem = scene;

    /// <summary>
    /// Closes the window. What was written is saved by itself; if it cannot be yet, it waits on the card, which is marked.
    /// A new card that nothing was typed into is dropped.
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

        // Where the user puts one is where the next of its kind goes near.
        if (card is not StartCard && ShownBoard is { } shown)
            shown.LastPlaced[card.GetType()] = card;

        var result = card switch
        {
            StartCard start => await startNodeService.SavePosition(start.DraftId, start.Left, start.Top),
            SceneDto scene => await sceneService.SavePosition(scene),
            CharacterDto character => await characterService.SavePosition(character),
            ChapterDto chapter => await chapterService.SavePosition(chapter),
            NoteDto note => await noteService.SavePosition(note),
            _ => OperationResult.Success()
        };
        if (!result.Succeeded)
            Warn("Cannot move card", result.Reason ?? "The new position could not be saved.");
    }

    /// <summary>
    /// Whether an arrow can be drawn that way. It goes from a scene to the scene that follows it, from a character to
    /// a scene the character is in, from a scene to a chapter the scene is in, from a chapter to the chapter that
    /// follows it, from the Start card to the first chapter, or from a note to anything it is attached to. Between chapters there is more to it: see
    /// <see cref="WhyNot"/>.
    /// </summary>
    public static bool CanJoin(ICanvasCard from, ICanvasCard to) => from != to && (from, to) is
        (SceneDto or CharacterDto, SceneDto) or (SceneDto or ChapterDto or StartCard, ChapterDto)
        or (NoteDto, SceneDto or CharacterDto or ChapterDto);

    /// <summary>
    /// Why an arrow cannot be drawn that way, though the two kinds of card can be joined: a few words to show beside
    /// it. Null if it can.
    /// </summary>
    public string? WhyNot(ICanvasCard from, ICanvasCard to)
    {
        if (from is not ChapterDto chapter || to is not ChapterDto)
            return null;

        // Drawn again between the same two, it is only moved.
        var arrows = ChapterArrows().Select(x => (x.From, x.To)).ToList();
        if (arrows.Contains((from, to)))
            return null;

        return ChapterPaths.Check(arrows, from, to) switch
        {
            ChapterPathFault.Loop => "That would make an endless loop",
            ChapterPathFault.SecondWayOn =>
                $"“{chapter.DisplayName}” already leads to “{((ChapterDto)arrows.First(x => x.From == from).To).DisplayName}”",
            _ => null
        };
    }

    private static NoteTarget NoteTargetOf(ICanvasCard card) => card switch
    {
        SceneDto => NoteTarget.Scene,
        CharacterDto => NoteTarget.Character,
        _ => NoteTarget.Chapter
    };

    private IEnumerable<ArrowViewModel> ChapterArrows() => Arrows.Where(x => x is { From: ChapterDto, To: ChapterDto });

    // Arrows that break the rules cannot be drawn any more, but a draft from before them may hold some.
    private void MarkFaults()
    {
        var chain = ChapterArrows().ToList();
        var arrows = chain.Select(x => (x.From, x.To)).ToList();

        foreach (var arrow in chain)
        {
            arrow.Warning = ChapterPaths.Check(arrows, arrow.From, arrow.To) switch
            {
                ChapterPathFault.Loop => "Part of an endless loop",
                ChapterPathFault.SecondWayOn => "A chapter can lead to only one other",
                _ => null
            };
        }
    }

    /// <summary>
    /// Draws an arrow from one card to another, or moves the one already joining them that way. Arrows are stored at
    /// once, like a card's place. Only saved cards can have them.
    /// </summary>
    public async Task Connect(ICanvasCard from, int fromAnchor, ICanvasCard to, int toAnchor)
    {
        if (!CanJoin(from, to) || from.IsNew || to.IsNew)
            return;

        // Another draft may be chosen while this is being stored.
        var list = Arrows;

        OperationResult result;
        int? linkId;
        switch (from, to)
        {
            case (StartCard start, ChapterDto first):
                // Its arrow goes by the draft it begins.
                result = await startNodeService.Connect(start.DraftId, fromAnchor, first.ChapterId, toAnchor);
                linkId = start.DraftId;
                break;
            case (SceneDto scene, SceneDto next):
                var (sceneResult, sceneLink) = await sceneLinkService.Connect(scene.SceneId, fromAnchor, next.SceneId, toAnchor);
                (result, linkId) = (sceneResult, sceneLink?.SceneLinkId);
                break;
            case (CharacterDto character, SceneDto scene):
                var (castResult, castLink) = await characterLinkService.Connect(character.CharacterId, fromAnchor, scene.SceneId, toAnchor);
                (result, linkId) = (castResult, castLink?.CharacterLinkId);
                break;
            case (SceneDto scene, ChapterDto chapter):
                var (placeResult, placeLink) = await sceneChapterLinkService.Connect(scene.SceneId, fromAnchor, chapter.ChapterId, toAnchor);
                (result, linkId) = (placeResult, placeLink?.SceneChapterLinkId);
                break;
            case (NoteDto note, SceneDto or CharacterDto or ChapterDto):
                var (noteResult, noteLink) = await noteLinkService.Connect(
                    note.NoteId, fromAnchor, NoteTargetOf(to), IdOf(to), toAnchor);
                (result, linkId) = (noteResult, noteLink?.NoteLinkId);
                break;
            case (ChapterDto chapter, ChapterDto next):
                var (chapterResult, chapterLink) = await chapterLinkService.Connect(chapter.ChapterId, fromAnchor, next.ChapterId, toAnchor);
                (result, linkId) = (chapterResult, chapterLink?.ChapterLinkId);
                break;
            default:
                return;
        }

        if (!result.Succeeded || linkId is null)
        {
            Warn("Cannot draw arrow", result.Reason ?? "The arrow could not be saved.");
            return;
        }

        // The story begins in one place, so a new arrow from Start takes the old one's.
        if (list.FirstOrDefault(x => x.From == from && (x.To == to || from is StartCard)) is { } replaced)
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

        var result = (arrow.From, arrow.To) switch
        {
            (StartCard, _) => await startNodeService.Disconnect(arrow.LinkId),
            (NoteDto, _) => await noteLinkService.Delete(arrow.LinkId),
            (CharacterDto, _) => await characterLinkService.Delete(arrow.LinkId),
            (SceneDto, ChapterDto) => await sceneChapterLinkService.Delete(arrow.LinkId),
            (ChapterDto, _) => await chapterLinkService.Delete(arrow.LinkId),
            _ => await sceneLinkService.Delete(arrow.LinkId)
        };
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
        MarkFaults();
        FindOffPath();
        IsEmpty = ShownBoard is { } shown && shown.Cards.All(x => x is StartCard);
        ShowsTally = ShownBoard is not null;

        MeasureBoard();
    }

    /// <summary>Room for every card, and for the arrows that bow out beyond them.</summary>
    public void MeasureBoard()
    {
        var right = Arrows.Select(x => x.Shape.Extent.Right).DefaultIfEmpty().Max();
        var bottom = Arrows.Select(x => x.Shape.Extent.Bottom).DefaultIfEmpty().Max();
        BoardWidth = Cards.Count == 0 ? 0 : Math.Max(Cards.Max(x => x.Left + x.Width), right) + GAP;
        BoardHeight = Cards.Count == 0 ? 0 : Math.Max(Cards.Max(x => x.Top + x.Height), bottom) + GAP;
    }

    /// <summary>
    /// The nearest free place to the card of this kind that was last added or moved, or else the last of its kind: below
    /// it if there is room, then beside it, then further out. With none of its kind yet, the first free place.
    /// </summary>
    private static (double Left, double Top) PlaceNear<T>(DraftBoard board, ObservableCollection<T> same)
        where T : class, ICanvasCard
    {
        var near = board.LastPlaced.GetValueOrDefault(typeof(T)) as T;
        if (near is null || !same.Contains(near))
            near = same.LastOrDefault();
        if (near is null)
            return FreePlace(board.Cards);

        var stepX = near.Width + GAP;
        var stepY = near.Height + GAP;

        // Cells around it, the closest first; below before beside, and either before above or to the left.
        var cells = Enumerable.Range(-NEAR_REACH, NEAR_REACH * 2 + 1)
            .SelectMany(col => Enumerable.Range(-NEAR_REACH, NEAR_REACH * 2 + 1).Select(row => (col, row)))
            .Where(x => x != (0, 0))
            .OrderBy(x => Math.Abs(x.col) + Math.Abs(x.row) + (x.col < 0 ? 0.6 : 0) + (x.row < 0 ? 0.8 : 0) + (x.col > 0 ? 0.1 : 0));

        foreach (var (col, row) in cells)
        {
            var left = near.Left + col * stepX;
            var top = near.Top + row * stepY;

            if (left >= 0 && top >= 0 && !board.Cards.Any(x => Overlaps(left, top, x)))
                return (left, top);
        }

        return FreePlace(board.Cards);
    }

    // A new card, with a gap's breadth left round it.
    private static bool Overlaps(double left, double top, ICanvasCard card) =>
        left < card.Left + card.Width + GAP / 2 && card.Left < left + CARD_WIDTH + GAP / 2
        && top < card.Top + card.Height + GAP / 2 && card.Top < top + CARD_HEIGHT + GAP / 2;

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

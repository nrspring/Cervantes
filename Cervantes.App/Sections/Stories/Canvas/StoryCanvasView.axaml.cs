using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

public partial class StoryCanvasView : UserControl
{
    // Further than this and a press is a drag; nearer and it is a click, which opens the card.
    private const double DRAG_THRESHOLD = 4;

    // An arrow dropped this close to a card it can go to, or anywhere on it, takes that card's nearest anchor.
    private const double SNAP_DISTANCE = 14;

    private Control? _card;
    private Point _pressedAt;
    private Point _startedAt;
    private bool _isDragging;
    private int _topmost;

    // An arrow that was refused stays in sight this long, so that the reason can be read.
    private static readonly TimeSpan REFUSAL_SHOWN = TimeSpan.FromSeconds(4);
    private DispatcherTimer? _refusal;

    // The arrow being drawn: where it starts, and where it would land if let go.
    private Control? _ring;
    private (ICanvasCard Card, int Anchor)? _from;
    private (ICanvasCard Card, int Anchor)? _to;

    public StoryCanvasView()
    {
        InitializeComponent();

        // Pressing anywhere is going on to something else.
        AddHandler(PointerPressedEvent, (_, _) => ClearRefusal(), RoutingStrategies.Tunnel);
    }

    private StoriesViewModel? Page => DataContext as StoriesViewModel;

    private StoryCanvasViewModel? ViewModel => Page?.CanvasPanel;

    private ItemsControl CardBoard => this.FindControl<ItemsControl>("Board")!;

    // A button in a flyout does not close it by itself. Posted: Click is raised before the button runs its command, and
    // closing the menu at once would take the command's binding with it.
    private void OnDraftMenuClick(object? sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(() => this.FindControl<Button>("DraftButton")?.Flyout?.Hide());

    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: ICanvasCard item } card || !e.GetCurrentPoint(card).Properties.IsLeftButtonPressed)
            return;

        _card = card;
        _isDragging = false;
        // Measured on the board, which stays put while the card moves.
        _pressedAt = e.GetPosition(CardBoard);
        _startedAt = new Point(item.Left, item.Top);

        // The card picked up goes on top of the others.
        if (CardBoard.ContainerFromItem(item) is { } container)
            container.ZIndex = ++_topmost;

        if (ViewModel is { } viewModel)
            viewModel.SelectedArrow = null;

        e.Pointer.Capture(card);
        e.Handled = true;
    }

    private void OnCardMoved(object? sender, PointerEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not ICanvasCard item)
            return;

        var moved = e.GetPosition(CardBoard) - _pressedAt;
        if (!_isDragging && Math.Abs(moved.X) < DRAG_THRESHOLD && Math.Abs(moved.Y) < DRAG_THRESHOLD)
            return;

        _isDragging = true;
        item.Left = Math.Round(Math.Max(0, _startedAt.X + moved.X));
        item.Top = Math.Round(Math.Max(0, _startedAt.Y + moved.Y));
    }

    private void OnCardReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not ICanvasCard item)
            return;

        var wasDragging = _isDragging;
        _card = null;
        e.Pointer.Capture(null);

        if (wasDragging)
            ViewModel?.MoveCardCommand.Execute(item);
        else
            Open(item);
    }

    private void Open(ICanvasCard item)
    {
        // Its window comes up over the card, and the pointer may never be seen to leave it.
        ViewModel?.Highlight(null);

        if (item is SceneDto scene)
            ViewModel?.OpenSceneCommand.Execute(scene);
        else if (item is CharacterDto character)
            Page?.CharactersPanel.OpenCharacterCommand.Execute(character);
        else if (item is ChapterDto chapter)
            Page?.ChaptersPanel.OpenChapterCommand.Execute(chapter);
        else if (item is NoteDto note)
            Page?.NotesPanel.OpenNoteCommand.Execute(note);
    }

    // The pointer was taken away mid-drag (another window came up): keep the card where it got to.
    private void OnCardCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not ICanvasCard item)
            return;

        _card = null;
        ViewModel?.Highlight(null);
        if (_isDragging)
            ViewModel?.MoveCardCommand.Execute(item);
    }

    private void OnCardKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && sender is Control { DataContext: ICanvasCard item })
        {
            Open(item);
            e.Handled = true;
        }
    }

    private void OnAnchorPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: ICanvasCard item } ring
            || (e.Source as Visual)?.FindAncestorOfType<AnchorDot>(includeSelf: true) is not { } dot
            || !e.GetCurrentPoint(ring).Properties.IsLeftButtonPressed)
            return;

        _ring = ring;
        _from = (item, dot.Anchor);
        _to = null;
        if (ViewModel is { } viewModel)
            viewModel.SelectedArrow = null;

        // So that Escape can call it off.
        Focus();
        // The cards the arrow could go to show their anchors.
        var surface = this.FindControl<Panel>("Surface")!;
        surface.Classes.Set("toScenes", item is SceneDto or CharacterDto or NoteDto);
        surface.Classes.Set("toChapters", item is SceneDto or ChapterDto or StartCard or NoteDto);
        surface.Classes.Set("toCharacters", item is NoteDto);
        var preview = this.FindControl<Avalonia.Controls.Canvas>("Preview")!;
        preview.Classes.Set("character", item is CharacterDto);
        preview.Classes.Set("note", item is NoteDto);
        Mark(_from, true);

        e.Pointer.Capture(ring);
        e.Handled = true;
    }

    private void OnAnchorMoved(object? sender, PointerEventArgs e)
    {
        if (sender != _ring || _from is not { } from)
            return;

        var pointer = e.GetPosition(CardBoard);
        var target = TargetAt(pointer, from.Card);
        if (target != _to)
        {
            Mark(_to, false);
            _to = target;
            Mark(_to, true);
        }

        var shape = ArrowGeometry.Between(
            ArrowGeometry.Anchor(from.Card, from.Anchor),
            ArrowGeometry.Outward(from.Anchor),
            target is { } t ? ArrowGeometry.Anchor(t.Card, t.Anchor) : pointer,
            target is { } u ? ArrowGeometry.Outward(u.Anchor) : null);

        this.FindControl<Avalonia.Controls.Shapes.Path>("PreviewLine")!.Data = shape.Line;
        this.FindControl<Avalonia.Controls.Shapes.Path>("PreviewHead")!.Data = shape.Head;
        // In the chapters' colour once it is on its way to or from one.
        var preview = this.FindControl<Avalonia.Controls.Canvas>("Preview")!;
        preview.Classes.Set("chapter", from.Card is not NoteDto && (from.Card is ChapterDto or StartCard || target?.Card is ChapterDto));
        Warn(target is { } over ? ViewModel?.WhyNot(from.Card, over.Card) : null, shape);
        preview.IsVisible = true;
    }

    // Turns the arrow being drawn red and says why beside it, or puts it back as it was.
    private void Warn(string? reason, ArrowShape? shape)
    {
        this.FindControl<Avalonia.Controls.Canvas>("Preview")!.Classes.Set("refused", reason is not null);

        var warning = this.FindControl<Panel>("PreviewWarning")!;
        warning.IsVisible = reason is not null;
        if (reason is null || shape is null)
            return;

        Avalonia.Controls.Canvas.SetLeft(warning, shape.WarningLeft);
        Avalonia.Controls.Canvas.SetTop(warning, shape.WarningTop);
        this.FindControl<Border>("PreviewWarningBadge")!.HorizontalAlignment = shape.WarningAlignment;
        this.FindControl<TextBlock>("PreviewWarningText")!.Text = reason;
    }

    private void ClearRefusal()
    {
        if (_refusal is null)
            return;

        _refusal.Stop();
        _refusal = null;
        Warn(null, null);
        this.FindControl<Avalonia.Controls.Canvas>("Preview")!.IsVisible = false;
    }

    private async void OnAnchorReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender != _ring || _from is not { } from)
            return;

        var to = _to;
        var refused = to is { } over && ViewModel?.WhyNot(from.Card, over.Card) is not null;
        StopDrawing();
        e.Pointer.Capture(null);

        if (refused)
        {
            // Left where it was let go, red, for a moment. Nothing is stored.
            this.FindControl<Avalonia.Controls.Canvas>("Preview")!.IsVisible = true;
            _refusal = new DispatcherTimer(REFUSAL_SHOWN, DispatcherPriority.Normal, (_, _) => ClearRefusal());
            _refusal.Start();
        }
        else if (to is { } target && ViewModel is { } viewModel)
        {
            await viewModel.Connect(from.Card, from.Anchor, target.Card, target.Anchor);
        }
    }

    // The pointer was taken away: no arrow.
    private void OnAnchorCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (sender == _ring)
            StopDrawing();
    }

    private void StopDrawing()
    {
        Mark(_from, false);
        Mark(_to, false);
        _ring = null;
        _from = null;
        _to = null;

        var surface = this.FindControl<Panel>("Surface")!;
        surface.Classes.Remove("toScenes");
        surface.Classes.Remove("toChapters");
        surface.Classes.Remove("toCharacters");
        this.FindControl<Avalonia.Controls.Canvas>("Preview")!.IsVisible = false;
    }

    /// <summary>
    /// The anchor an arrow from <paramref name="source"/> would land on with the pointer there, if any. Only cards the
    /// arrow can go to are considered.
    /// </summary>
    private (ICanvasCard Card, int Anchor)? TargetAt(Point pointer, ICanvasCard source)
    {
        if (ViewModel is not { } viewModel)
            return null;

        // The card under the pointer, or the nearest within reach; of two on top of each other, the upper one.
        var card = viewModel.Cards
            .Where(x => (x == source || StoryCanvasViewModel.CanJoin(source, x)) && !x.IsNew
                && Distance(pointer, x) <= (x == source ? 0 : SNAP_DISTANCE))
            .OrderBy(x => Distance(pointer, x))
            .ThenByDescending(x => CardBoard.ContainerFromItem(x)?.ZIndex ?? 0)
            .ThenByDescending(x => viewModel.Cards.IndexOf(x))
            .FirstOrDefault();

        if (card is null || card == source)
            return null;

        var anchor = Enumerable.Range(0, AnchorConstants.COUNT)
            .MinBy(x => ArrowGeometry.Length(ArrowGeometry.Anchor(card, x) - pointer));

        return (card, anchor);
    }

    /// <summary>How far the point is from the card; nothing if it is on it.</summary>
    private static double Distance(Point point, ICanvasCard card) => ArrowGeometry.Length(new Point(
        Math.Max(0, Math.Max(card.Left - point.X, point.X - card.Left - card.Width)),
        Math.Max(0, Math.Max(card.Top - point.Y, point.Y - card.Top - card.Height))));

    /// <summary>Lights up, or puts out, an end of the arrow being drawn: the anchor and its card.</summary>
    private void Mark((ICanvasCard Card, int Anchor)? end, bool on)
    {
        if (end is not { } at || CardBoard.ContainerFromItem(at.Card) is not { } container)
            return;

        foreach (var visual in container.GetVisualDescendants())
        {
            if (visual is AnchorDot dot && dot.Anchor == at.Anchor)
                dot.Classes.Set("target", on);
            else if (visual is Panel panel && panel.Classes.Contains("Node"))
                panel.Classes.Set("target", on);
        }
    }

    // The card under the pointer lights the cards it is tied to.
    private void OnNodeEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: ICanvasCard card })
            ViewModel?.Highlight(card);
    }

    private void OnNodeExited(object? sender, PointerEventArgs e) => ViewModel?.Highlight(null);

    // A card has come to its size, or a new one: the card is told, so that its arrows and the board follow.
    private void OnNodeSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is not Control { DataContext: ICanvasCard card } || ViewModel is not { } viewModel)
            return;

        (card.Width, card.Height) = (e.NewSize.Width, e.NewSize.Height);
        viewModel.MeasureBoard();
    }

    private void OnArrowPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: ArrowViewModel arrow } line
            || !e.GetCurrentPoint(line).Properties.IsLeftButtonPressed || ViewModel is not { } viewModel)
            return;

        viewModel.SelectedArrow = arrow;

        // So that the Delete key reaches the canvas.
        Focus();
        e.Handled = true;
    }

    private void OnBackgroundPressed(object? sender, PointerPressedEventArgs e)
    {
        // The button on the arrow handles its own press, and so does everything else that can be pressed.
        if (ViewModel is { } viewModel)
            viewModel.SelectedArrow = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
            return;

        if (_from is not null)
        {
            if (e.Key == Key.Escape)
            {
                StopDrawing();
                e.Handled = true;
            }
        }
        else if (_refusal is not null && e.Key == Key.Escape)
        {
            ClearRefusal();
            e.Handled = true;
        }
        else if (ViewModel is { SelectedArrow: not null } viewModel)
        {
            if (e.Key is Key.Delete or Key.Back)
            {
                viewModel.RemoveArrowCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                viewModel.SelectedArrow = null;
                e.Handled = true;
            }
        }
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Scenes.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

public partial class StoryCanvasView : UserControl
{
    // Further than this and a press is a drag; nearer and it is a click, which opens the scene.
    private const double DRAG_THRESHOLD = 4;

    // An arrow dropped this close to a card, or anywhere on it, takes that card's nearest anchor.
    private const double SNAP_DISTANCE = 14;

    private Control? _card;
    private Point _pressedAt;
    private Point _startedAt;
    private bool _isDragging;
    private int _topmost;

    // The arrow being drawn: where it starts, and where it would land if let go.
    private Control? _ring;
    private (SceneDto Scene, int Anchor)? _from;
    private (SceneDto Scene, int Anchor)? _to;

    public StoryCanvasView() => InitializeComponent();

    private StoryCanvasViewModel? ViewModel => (DataContext as StoriesViewModel)?.CanvasPanel;

    private ItemsControl SceneBoard => this.FindControl<ItemsControl>("Board")!;

    // A button in a flyout does not close it by itself. Posted: Click is raised before the button runs its command, and
    // closing the menu at once would take the command's binding with it.
    private void OnDraftMenuClick(object? sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(() => this.FindControl<Button>("DraftButton")?.Flyout?.Hide());

    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: SceneDto scene } card || !e.GetCurrentPoint(card).Properties.IsLeftButtonPressed)
            return;

        _card = card;
        _isDragging = false;
        // Measured on the board, which stays put while the card moves.
        _pressedAt = e.GetPosition(SceneBoard);
        _startedAt = new Point(scene.Left, scene.Top);

        // The card picked up goes on top of the others.
        if (SceneBoard.ContainerFromItem(scene) is { } container)
            container.ZIndex = ++_topmost;

        if (ViewModel is { } viewModel)
            viewModel.SelectedArrow = null;

        e.Pointer.Capture(card);
        e.Handled = true;
    }

    private void OnCardMoved(object? sender, PointerEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not SceneDto scene)
            return;

        var moved = e.GetPosition(SceneBoard) - _pressedAt;
        if (!_isDragging && Math.Abs(moved.X) < DRAG_THRESHOLD && Math.Abs(moved.Y) < DRAG_THRESHOLD)
            return;

        _isDragging = true;
        scene.Left = Math.Round(Math.Max(0, _startedAt.X + moved.X));
        scene.Top = Math.Round(Math.Max(0, _startedAt.Y + moved.Y));
    }

    private void OnCardReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not SceneDto scene)
            return;

        var wasDragging = _isDragging;
        _card = null;
        e.Pointer.Capture(null);

        if (wasDragging)
            ViewModel?.MoveSceneCommand.Execute(scene);
        else
            ViewModel?.OpenSceneCommand.Execute(scene);
    }

    // The pointer was taken away mid-drag (another window came up): keep the card where it got to.
    private void OnCardCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (sender != _card || _card?.DataContext is not SceneDto scene)
            return;

        _card = null;
        if (_isDragging)
            ViewModel?.MoveSceneCommand.Execute(scene);
    }

    private void OnCardKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space && sender is Control { DataContext: SceneDto scene })
        {
            ViewModel?.OpenSceneCommand.Execute(scene);
            e.Handled = true;
        }
    }

    private void OnAnchorPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: SceneDto scene } ring
            || (e.Source as Visual)?.FindAncestorOfType<AnchorDot>(includeSelf: true) is not { } dot
            || !e.GetCurrentPoint(ring).Properties.IsLeftButtonPressed)
            return;

        _ring = ring;
        _from = (scene, dot.Anchor);
        _to = null;
        if (ViewModel is { } viewModel)
            viewModel.SelectedArrow = null;

        // So that Escape can call it off.
        Focus();
        this.FindControl<Panel>("Surface")!.Classes.Add("drawing");
        Mark(_from, true);

        e.Pointer.Capture(ring);
        e.Handled = true;
    }

    private void OnAnchorMoved(object? sender, PointerEventArgs e)
    {
        if (sender != _ring || _from is not { } from)
            return;

        var pointer = e.GetPosition(SceneBoard);
        var target = TargetAt(pointer, from.Scene);
        if (target != _to)
        {
            Mark(_to, false);
            _to = target;
            Mark(_to, true);
        }

        var shape = ArrowGeometry.Between(
            ArrowGeometry.Anchor(from.Scene.Left, from.Scene.Top, from.Anchor),
            ArrowGeometry.Outward(from.Anchor),
            target is { } t ? ArrowGeometry.Anchor(t.Scene.Left, t.Scene.Top, t.Anchor) : pointer,
            target is { } u ? ArrowGeometry.Outward(u.Anchor) : null);

        this.FindControl<Avalonia.Controls.Shapes.Path>("PreviewLine")!.Data = shape.Line;
        this.FindControl<Avalonia.Controls.Shapes.Path>("PreviewHead")!.Data = shape.Head;
        this.FindControl<Avalonia.Controls.Canvas>("Preview")!.IsVisible = true;
    }

    private async void OnAnchorReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender != _ring || _from is not { } from)
            return;

        var to = _to;
        StopDrawing();
        e.Pointer.Capture(null);

        if (to is { } target && ViewModel is { } viewModel)
            await viewModel.Connect(from.Scene, from.Anchor, target.Scene, target.Anchor);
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

        this.FindControl<Panel>("Surface")!.Classes.Remove("drawing");
        this.FindControl<Avalonia.Controls.Canvas>("Preview")!.IsVisible = false;
    }

    /// <summary>The anchor an arrow from <paramref name="source"/> would land on with the pointer there, if any.</summary>
    private (SceneDto Scene, int Anchor)? TargetAt(Point pointer, SceneDto source)
    {
        if (ViewModel is not { } viewModel)
            return null;

        // The card under the pointer, or the nearest within reach; of two on top of each other, the upper one.
        var card = viewModel.Scenes
            .Where(x => !x.IsNew && Distance(pointer, x) <= (x == source ? 0 : SNAP_DISTANCE))
            .OrderBy(x => Distance(pointer, x))
            .ThenByDescending(x => SceneBoard.ContainerFromItem(x)?.ZIndex ?? 0)
            .ThenByDescending(x => viewModel.Scenes.IndexOf(x))
            .FirstOrDefault();

        if (card is null || card == source)
            return null;

        var anchor = Enumerable.Range(0, AnchorConstants.COUNT)
            .MinBy(x => ArrowGeometry.Length(ArrowGeometry.Anchor(card.Left, card.Top, x) - pointer));

        return (card, anchor);
    }

    /// <summary>How far the point is from the scene's card; nothing if it is on it.</summary>
    private static double Distance(Point point, SceneDto scene) => ArrowGeometry.Length(new Point(
        Math.Max(0, Math.Max(scene.Left - point.X, point.X - scene.Left - StoryCanvasViewModel.CARD_WIDTH)),
        Math.Max(0, Math.Max(scene.Top - point.Y, point.Y - scene.Top - StoryCanvasViewModel.CARD_HEIGHT))));

    /// <summary>Lights up, or puts out, an end of the arrow being drawn: the anchor and its card.</summary>
    private void Mark((SceneDto Scene, int Anchor)? end, bool on)
    {
        if (end is not { } at || SceneBoard.ContainerFromItem(at.Scene) is not { } container)
            return;

        foreach (var visual in container.GetVisualDescendants())
        {
            if (visual is AnchorDot dot && dot.Anchor == at.Anchor)
                dot.Classes.Set("target", on);
            else if (visual is Panel panel && panel.Classes.Contains("SceneNode"))
                panel.Classes.Set("target", on);
        }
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

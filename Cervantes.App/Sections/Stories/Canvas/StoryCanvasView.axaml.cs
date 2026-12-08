using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Cervantes.Services.Scenes.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

public partial class StoryCanvasView : UserControl
{
    // Further than this and a press is a drag; nearer and it is a click, which opens the scene.
    private const double DRAG_THRESHOLD = 4;

    private Control? _card;
    private Point _pressedAt;
    private Point _startedAt;
    private bool _isDragging;
    private int _topmost;

    public StoryCanvasView() => InitializeComponent();

    private StoryCanvasViewModel? ViewModel => (DataContext as StoriesViewModel)?.CanvasPanel;

    private Control SceneBoard => this.FindControl<ItemsControl>("Board")!;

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
        if (card.Parent is Control container)
            container.ZIndex = ++_topmost;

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
}

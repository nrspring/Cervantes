using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Cervantes.App.Sections.Stories.Chapters;

public partial class ChapterEditView : UserControl
{
    public ChapterEditView()
    {
        InitializeComponent();

        // Another draft's version is read from its top. The row of drafts is the only thing here that is chosen from.
        AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) => ScrollToTop());
    }

    /// <summary>Puts the cursor in the name, so typing and Escape work as soon as the window is up.</summary>
    public void FocusName()
    {
        ScrollToTop();
        this.FindControl<TextBox>("NameBox")?.Focus();
    }

    private void ScrollToTop()
    {
        // The sheet is one control for every chapter: open it at the top, not where the last one was left.
        if (this.FindControl<TextBox>("TextEditor") is { } editor)
        {
            editor.CaretIndex = editor.SelectionStart = editor.SelectionEnd = 0;
            if (editor.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } sheet)
                sheet.Offset = default;
        }
        if (this.FindControl<ScrollViewer>("Attached") is { } attached)
            attached.Offset = default;
    }

    // Turning to another chapter is like opening it. Posted: the button's command has yet to run.
    private void OnTurn(object? sender, RoutedEventArgs e) =>
        Dispatcher.UIThread.Post(FocusName, DispatcherPriority.Background);
}

using Avalonia.Controls;

namespace Cervantes.App.Sections.Stories.Chapters;

public partial class ChapterEditView : UserControl
{
    public ChapterEditView() => InitializeComponent();

    /// <summary>Puts the cursor in the name, so typing and Escape work as soon as the window is up.</summary>
    public void FocusName()
    {
        // The sheet is one control for every chapter: open it at the top, not where the last one was left.
        if (this.FindControl<TextBox>("TextEditor") is { } editor)
            editor.CaretIndex = 0;
        if (this.FindControl<ScrollViewer>("Attached") is { } attached)
            attached.Offset = default;

        this.FindControl<TextBox>("NameBox")?.Focus();
    }
}

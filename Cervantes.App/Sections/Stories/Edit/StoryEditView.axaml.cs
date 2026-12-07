using Avalonia.Controls;

namespace Cervantes.App.Sections.Stories.Edit;

public partial class StoryEditView : UserControl
{
    public StoryEditView() => InitializeComponent();

    /// <summary>Puts the cursor in the title, so typing and Escape work as soon as the window is up.</summary>
    public void FocusTitle() => this.FindControl<TextBox>("TitleBox")?.Focus();
}

using Avalonia.Controls;

namespace Cervantes.App.Sections.Stories.Drafts;

public partial class CheckpointView : UserControl
{
    public CheckpointView() => InitializeComponent();

    /// <summary>Puts the cursor in the name, so typing and Escape work as soon as the window is up.</summary>
    public void FocusName() => this.FindControl<TextBox>("NameBox")?.Focus();
}

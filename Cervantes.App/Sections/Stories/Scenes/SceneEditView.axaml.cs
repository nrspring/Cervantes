using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Cervantes.App.Sections.Stories.Scenes;

public partial class SceneEditView : UserControl
{
    public SceneEditView()
    {
        InitializeComponent();

        // Another draft's version is read from its top. The row of drafts is the only thing here that is chosen from.
        AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) =>
        {
            if (this.FindControl<ScrollViewer>("Body") is { } body)
                body.Offset = default;
        });
    }

    /// <summary>Puts the cursor in the name, so typing and Escape work as soon as the window is up.</summary>
    public void FocusName() => this.FindControl<TextBox>("NameBox")?.Focus();
}

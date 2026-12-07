using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Sections.Stories.Scenes;

namespace Cervantes.App.Sections.Stories;

public partial class StoriesView : UserControl
{
    public StoriesView()
    {
        InitializeComponent();

        var details = this.FindControl<StoryEditView>("Details")!;
        var draft = this.FindControl<DraftEditView>("Draft")!;
        var scene = this.FindControl<SceneEditView>("Scene")!;

        Wire("DetailsBackdrop", details.FocusTitle, page => page.EditPanel.CloseDetailsCommand);
        Wire("DraftBackdrop", draft.FocusName, page => page.DraftsPanel.DismissDraftCommand);
        Wire("SceneBackdrop", scene.FocusName, page => page.CanvasPanel.CloseSceneCommand);
    }

    /// <summary>What each window over the page does: takes the cursor when it opens, closes on a click outside it.</summary>
    private void Wire(string backdropName, Action focus, Func<StoriesViewModel, ICommand> close)
    {
        var backdrop = this.FindControl<Border>(backdropName)!;

        backdrop.PropertyChanged += (_, e) =>
        {
            // Posted: a field can only take focus once the window has been laid out.
            if (e.Property == IsVisibleProperty && backdrop.IsVisible)
                Dispatcher.UIThread.Post(focus, DispatcherPriority.Background);
        };

        // A click on the dimmed area closes the window; clicks inside it are not ours.
        backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, backdrop) && e.GetCurrentPoint(backdrop).Properties.IsLeftButtonPressed
                && DataContext is StoriesViewModel page)
                close(page).Execute(null);
        };
    }
}

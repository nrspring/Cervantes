using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Cervantes.App.Sections.Stories.Edit;

namespace Cervantes.App.Sections.Stories;

public partial class StoriesView : UserControl
{
    public StoriesView()
    {
        InitializeComponent();

        var backdrop = this.FindControl<Border>("DetailsBackdrop")!;
        var details = this.FindControl<StoryEditView>("Details")!;

        backdrop.PropertyChanged += (_, e) =>
        {
            // Posted: the title can only take focus once the window has been laid out.
            if (e.Property == IsVisibleProperty && e.GetNewValue<bool>())
                Dispatcher.UIThread.Post(details.FocusTitle, DispatcherPriority.Background);
        };

        // A click on the dimmed area outside the window closes it; clicks inside it are not ours.
        backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, backdrop) && e.GetCurrentPoint(backdrop).Properties.IsLeftButtonPressed)
                (DataContext as StoriesViewModel)?.EditPanel.CloseDetailsCommand.Execute(null);
        };
    }
}

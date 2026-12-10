using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Cervantes.App.Sections.Stories.Chapters;
using Cervantes.App.Sections.Stories.Characters;
using Cervantes.App.Sections.Stories.Drafts;
using Cervantes.App.Sections.Stories.Edit;
using Cervantes.App.Sections.Stories.Export;
using Cervantes.App.Sections.Stories.Notes;
using Cervantes.App.Sections.Stories.Scenes;

namespace Cervantes.App.Sections.Stories;

public partial class StoriesView : UserControl
{
    public StoriesView()
    {
        InitializeComponent();

        var details = this.FindControl<StoryEditView>("Details")!;
        var draft = this.FindControl<DraftEditView>("Draft")!;
        var checkpoint = this.FindControl<CheckpointView>("Checkpoint")!;
        var scene = this.FindControl<SceneEditView>("Scene")!;
        var character = this.FindControl<CharacterEditView>("Character")!;
        var chapter = this.FindControl<ChapterEditView>("Chapter")!;
        var note = this.FindControl<NoteEditView>("Note")!;
        var export = this.FindControl<ExportView>("Export")!;

        Wire("DetailsBackdrop", details.FocusTitle, page => page.EditPanel.CloseDetailsCommand);
        Wire("DraftBackdrop", draft.FocusName, page => page.DraftsPanel.DismissDraftCommand);
        Wire("CheckpointBackdrop", checkpoint.FocusName, page => page.DraftsPanel.DismissCheckpointCommand);
        Wire("SceneBackdrop", scene.FocusName, page => page.CanvasPanel.CloseSceneCommand);
        Wire("CharacterBackdrop", character.FocusName, page => page.CharactersPanel.CloseCharacterCommand);
        Wire("NoteBackdrop", note.FocusName, page => page.NotesPanel.CloseNoteCommand);
        Wire("ChapterBackdrop", chapter.FocusName, page => page.ChaptersPanel.CloseChapterCommand);
        Wire("ExportBackdrop", export.FocusClose, page => page.ExportPanel.CloseCommand);

        var save = this.FindControl<Button>("AskSave")!;
        var cancel = this.FindControl<Button>("AskCancel")!;
        Wire("AskBackdrop", () => (save.IsVisible ? save : cancel).Focus(), page => page.Unsaved.AnswerCancelCommand);

        // Escape answers the question only. Taken on the way down, so no window beneath also closes.
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape && DataContext is StoriesViewModel { Unsaved.IsAsking: true } page)
            {
                page.Unsaved.AnswerCancelCommand.Execute(null);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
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

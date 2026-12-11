using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Data.Entities;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Notes.Interfaces;

namespace Cervantes.App.Sections.Stories.Notes;

/// <summary>
/// The note (<c>CurrentItem</c>) whose window is up. The cards themselves, and their arrows, are the canvas's.
/// </summary>
public partial class NotesViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    INoteService noteService,
    StoryCanvasViewModel canvas)
    : EditPanelViewModelBase<NoteDto, Note>(parent, notificationManager)
{
    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // A half-answered "delete?" must not be waiting for the next note, nor an arrow stay picked behind its window.
        if (e.PropertyName == nameof(CurrentItem))
        {
            IsConfirmingDelete = false;
            if (CurrentItem is not null)
                canvas.SelectedArrow = null;
        }
    }

    public override async Task SendMessage(object parent, string message, object? data = null)
    {
        await base.SendMessage(parent, message, data);

        // Another draft's canvas is coming up.
        if (parent != this && message == AppMessageConstants.DRAFT_CHOSEN)
            CurrentItem = null;
    }

    /// <summary>Puts a blank card on the canvas and opens it.</summary>
    [RelayCommand]
    private async Task AddNote()
    {
        if (await canvas.AddNoteCard() is { } note)
            CurrentItem = note;
    }

    [RelayCommand]
    private void OpenNote(NoteDto note) => CurrentItem = note;

    /// <summary>
    /// Closes the window. What was written is saved by itself; if it cannot be yet, it waits on the card, which is marked.
    /// A new card that nothing was typed into is dropped.
    /// </summary>
    [RelayCommand]
    private void CloseNote()
    {
        var note = CurrentItem;
        CurrentItem = null;

        if (note is { IsNew: true, IsBlank: true })
            canvas.Forget(note);
    }

    /// <summary>Takes away a never-saved note, closing its window if that is up.</summary>
    public void Forget(NoteDto note)
    {
        if (CurrentItem == note)
            CurrentItem = null;

        canvas.Forget(note);
    }

    public override async Task SaveItem()
    {
        var note = CurrentItem;
        if (note is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await noteService.SaveItem(note);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save note", result.Reason ?? "The note could not be saved.");
                return;
            }

            NotificationManager.ShowSaved("Note saved", $"“{note.DisplayName}” is safely on its card.");
            CurrentItem = null;
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task Delete()
    {
        var note = CurrentItem;
        if (note is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await noteService.DeleteNote(note);
            if (!result.Succeeded)
            {
                Warn("Cannot delete note", result.Reason ?? "The note could not be deleted.");
                return;
            }

            Forget(note);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

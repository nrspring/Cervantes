using System.ComponentModel;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NRS.Mvvm.ViewModels;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Sections.Stories.LookBack;
using Cervantes.App.Support.Constants;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.Data.Entities;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Characters.Interfaces;

namespace Cervantes.App.Sections.Stories.Characters;

/// <summary>
/// The character (<c>CurrentItem</c>) whose window is up. The cards themselves, and their arrows, are the canvas's.
/// </summary>
public partial class CharactersViewModel(
    PageViewModel parent,
    INotificationManager notificationManager,
    ICharacterService characterService,
    StoryCanvasViewModel canvas)
    : EditPanelViewModelBase<CharacterDto, Character>(parent, notificationManager)
{
    /// <summary>True while the delete button is asking "are you sure?".</summary>
    [ObservableProperty]
    private bool isConfirmingDelete;

    private LookBackViewModel? _lookBack;

    /// <summary>What the window is showing: the character, or their version in another draft.</summary>
    public LookBackViewModel LookBack => _lookBack ??= canvas.CreateLookBack();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // A half-answered "delete?" must not be waiting for the next character, nor an arrow stay picked behind its window.
        if (e.PropertyName == nameof(CurrentItem))
        {
            IsConfirmingDelete = false;
            if (CurrentItem is not null)
                canvas.SelectedArrow = null;
            _ = LookBack.Open(CurrentItem);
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
    private async Task AddCharacter()
    {
        if (await canvas.AddCharacterCard() is { } character)
            CurrentItem = character;
    }

    [RelayCommand]
    private void OpenCharacter(CharacterDto character) => CurrentItem = character;

    /// <summary>
    /// Closes the window. Unsaved changes stay on the card, which stays marked. A new card that nothing was typed
    /// into is dropped.
    /// </summary>
    [RelayCommand]
    private void CloseCharacter()
    {
        var character = CurrentItem;
        CurrentItem = null;

        if (character is { IsNew: true, IsBlank: true })
            canvas.Forget(character);
    }

    /// <summary>Takes away a never-saved character, closing its window if that is up.</summary>
    public void Forget(CharacterDto character)
    {
        if (CurrentItem == character)
            CurrentItem = null;

        canvas.Forget(character);
    }

    public override async Task SaveItem()
    {
        var character = CurrentItem;
        if (character is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await characterService.SaveItem(character);

            // Refused. Leave the window as it is so the user can fix it.
            if (!result.Succeeded)
            {
                Warn("Cannot save character", result.Reason ?? "The character could not be saved.");
                return;
            }

            NotificationManager.ShowSaved("Character saved", $"“{character.DisplayName}” is safely on the cast list.");
            CurrentItem = null;
        }
        finally
        {
            IsSpinning = false;
        }
    }

    [RelayCommand]
    private async Task Cancel()
    {
        var character = CurrentItem;
        if (character is null)
            return;

        // A brand-new character has no saved state to revert to, so discard it.
        if (character.IsNew)
            Forget(character);
        else
            await character.RollBackChaneges();
    }

    [RelayCommand]
    private async Task Delete()
    {
        var character = CurrentItem;
        if (character is null)
            return;

        IsSpinning = true;
        try
        {
            var result = await characterService.DeleteCharacter(character);
            if (!result.Succeeded)
            {
                Warn("Cannot delete character", result.Reason ?? "The character could not be deleted.");
                return;
            }

            Forget(character);
        }
        finally
        {
            IsSpinning = false;
        }
    }

    private void Warn(string title, string message) =>
        NotificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

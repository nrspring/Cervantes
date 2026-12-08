using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Cervantes.App.Support.Spelling;
using Cervantes.Services.Characters.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>The names of the characters on the canvas are not spelling mistakes.</summary>
public partial class StoryCanvasViewModel
{
    // The characters being listened to.
    private readonly List<CharacterDto> _named = [];

    partial void OnCharactersChanged(ObservableCollection<CharacterDto>? oldValue, ObservableCollection<CharacterDto> newValue)
    {
        if (oldValue is not null)
            oldValue.CollectionChanged -= OnCharacterListChanged;

        newValue.CollectionChanged += OnCharacterListChanged;
        ListenToCharacters();
    }

    private void OnCharacterListChanged(object? sender, NotifyCollectionChangedEventArgs e) => ListenToCharacters();

    private void ListenToCharacters()
    {
        foreach (var character in _named)
            character.PropertyChanged -= OnCharacterChanged;

        _named.Clear();
        _named.AddRange(Characters);

        foreach (var character in _named)
            character.PropertyChanged += OnCharacterChanged;

        NameCharacters();
    }

    private void OnCharacterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CharacterDto.Name))
            NameCharacters();
    }

    private void NameCharacters() => Speller.AcceptNames(_named.Select(x => x.Name));
}

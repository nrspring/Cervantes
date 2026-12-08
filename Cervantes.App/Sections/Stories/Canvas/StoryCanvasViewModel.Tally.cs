using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Cervantes.Services.Chapters.Dto;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// How much is written in the chapters of the draft on show, kept up as it is typed. Nothing but chapter text counts.
/// </summary>
public partial class StoryCanvasViewModel
{
    // The chapters being listened to.
    private readonly List<ChapterDto> _counted = [];

    /// <summary>A draft is showing and loaded, so there is something to count.</summary>
    [ObservableProperty]
    private bool showsTally;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WordsLabel))]
    private int wordCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CharactersLabel))]
    private int characterCount;

    public string WordsLabel => WordCount == 1 ? "word" : "words";

    public string CharactersLabel => CharacterCount == 1 ? "character" : "characters";

    partial void OnChaptersChanged(ObservableCollection<ChapterDto>? oldValue, ObservableCollection<ChapterDto> newValue)
    {
        if (oldValue is not null)
            oldValue.CollectionChanged -= OnChapterListChanged;

        newValue.CollectionChanged += OnChapterListChanged;
        ListenToChapters();
    }

    private void OnChapterListChanged(object? sender, NotifyCollectionChangedEventArgs e) => ListenToChapters();

    private void ListenToChapters()
    {
        foreach (var chapter in _counted)
            chapter.PropertyChanged -= OnChapterChanged;

        _counted.Clear();
        _counted.AddRange(Chapters);

        foreach (var chapter in _counted)
            chapter.PropertyChanged += OnChapterChanged;

        CountChapters();
    }

    private void OnChapterChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Writing on a blank card gives the book something to miss.
        if (e.PropertyName is nameof(ChapterDto.Name) or nameof(ChapterDto.Text))
            FindOffPath();

        if (e.PropertyName == nameof(ChapterDto.Text))
            CountChapters();
        else if (e.PropertyName == nameof(ChapterDto.IsNew) && sender is ChapterDto { IsNew: false } saved)
            _ = ShowStartArrow(saved);
    }

    private void CountChapters()
    {
        WordCount = _counted.Sum(x => x.WordCount);
        CharacterCount = _counted.Sum(x => x.CharacterCount);
    }
}

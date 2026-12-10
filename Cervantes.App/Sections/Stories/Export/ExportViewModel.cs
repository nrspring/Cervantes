using System.Runtime.CompilerServices;
using Avalonia.Controls.Notifications;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cervantes.App.Sections.Stories.Canvas;
using Cervantes.App.Support.ExtensionMethods;
using Cervantes.App.Support.Models;
using Cervantes.App.Support.Services;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Export.Implementations;
using Cervantes.Services.Export.Interfaces;
using Cervantes.Services.Export.Models;
using Cervantes.Services.Settings.Interfaces;

namespace Cervantes.App.Sections.Stories.Export;

/// <summary>
/// The window that makes a PDF of the draft on show: the choices, and the pages as those choices would set them.
/// </summary>
public partial class ExportViewModel(
    StoriesViewModel page,
    INotificationManager notificationManager,
    IBookService bookService,
    ISettingsService settingsService,
    IFileDialogService fileDialogService,
    ITextExportService textExportService) : ObservableObject
{
    // Twice the width it is shown at or so, to stay sharp.
    private const int PREVIEW_PIXELS = 900;

    private BookOptions _options = new();
    private BookContent? _content;
    private BookLayout? _layout;

    // Each change of choices or of page makes what is still being drawn for the last one out of date.
    private int _setting;
    private int _drawing;

    [ObservableProperty]
    private bool isOpen;

    [ObservableProperty]
    private bool isSaving;

    [ObservableProperty]
    private Bitmap? preview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLabel))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    private int pageIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLabel), nameof(Summary))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    private int pageCount;

    /// <summary>The story and draft being printed.</summary>
    public string Heading { get; private set; } = string.Empty;

    /// <summary>There is a first chapter to start from.</summary>
    public bool HasBook => _content is { Chapters.Count: > 0 };

    public bool HasCover => _content?.Cover is { Length: > 0 };

    public IReadOnlyList<string> Notes => _content?.Notes ?? [];

    public string PageLabel => PageCount == 0 ? string.Empty : $"Page {PageIndex + 1} of {PageCount}";

    public string Summary
    {
        get
        {
            if (_content is not { Chapters.Count: > 0 } content)
                return string.Empty;

            var words = content.Chapters.Sum(x => x.Words);
            return $"{Count(content.Chapters.Count, "chapter")} · {Count(words, "word")} · {Count(PageCount, "page")}";
        }
    }

    // ───────────── The choices ─────────────

    public IReadOnlyList<CodeOption> PageSizes { get; } =
        BookPageSizes.All.Select(x => new CodeOption(x.Code, x.Label)).ToList();

    public IReadOnlyList<CodeOption> Typefaces { get; } =
        bookService.Typefaces.Select(x => new CodeOption(x, x.Replace(" Linotype", "").Replace(" New Roman", ""))).ToList();

    public IReadOnlyList<CodeOption> TypeSizes { get; } =
        new[] { 10, 11, 12, 13 }.Select(x => new CodeOption(x.ToString(), $"{x} pt")).ToList();

    public IReadOnlyList<CodeOption> NumberPlaces { get; } =
    [
        new(BookPageNumbers.NONE, "None"),
        new(BookPageNumbers.BOTTOM_CENTER, "Bottom middle"),
        new(BookPageNumbers.BOTTOM_OUTER, "Bottom edge"),
        new(BookPageNumbers.TOP_OUTER, "Top edge")
    ];

    public IReadOnlyList<CodeOption> Ornaments { get; } =
    [
        new(BookOrnamentStyles.NONE, "None"),
        new(BookOrnamentStyles.FLOURISH, "Flourish"),
        new(BookOrnamentStyles.RULE, "Diamond rule"),
        new(BookOrnamentStyles.STARS, "Stars")
    ];

    public IReadOnlyList<CodeOption> Borders { get; } =
    [
        new(BookBorders.NONE, "None"),
        new(BookBorders.FINE, "Fine line"),
        new(BookBorders.CORNERED, "Cornered")
    ];

    // A picker gives null while its list is being filled, which is not a choice.
    public string? PageSize
    {
        get => _options.PageSize;
        set => Choose(_options.PageSize, value, x => _options.PageSize = x!);
    }

    public string? Typeface
    {
        get => _options.Typeface;
        set => Choose(_options.Typeface, value, x => _options.Typeface = x!);
    }

    public string? TypeSize
    {
        get => _options.TypeSize.ToString();
        set => Choose(TypeSize, value, x => _options.TypeSize = int.Parse(x!));
    }

    public string? PageNumbers
    {
        get => _options.PageNumbers;
        set => Choose(_options.PageNumbers, value, x => _options.PageNumbers = x!);
    }

    public string? Ornament
    {
        get => _options.Ornament;
        set => Choose(_options.Ornament, value, x => _options.Ornament = x!);
    }

    public string? Border
    {
        get => _options.Border;
        set => Choose(_options.Border, value, x => _options.Border = x!);
    }

    public bool DropCapitals
    {
        get => _options.DropCapitals;
        set => Choose(_options.DropCapitals, value, x => _options.DropCapitals = x);
    }

    public bool TitlePage
    {
        get => _options.TitlePage;
        set => Choose(_options.TitlePage, value, x => _options.TitlePage = x);
    }

    public string Author
    {
        get => _options.Author ?? string.Empty;
        set => Choose(Author, value ?? string.Empty, x => _options.Author = x);
    }

    public bool CoverPicture
    {
        get => _options.CoverPicture;
        set => Choose(_options.CoverPicture, value, x => _options.CoverPicture = x);
    }

    public bool Contents
    {
        get => _options.Contents;
        set => Choose(_options.Contents, value, x => _options.Contents = x);
    }

    public bool ChapterNumbers
    {
        get => _options.ChapterNumbers;
        set => Choose(_options.ChapterNumbers, value, x => _options.ChapterNumbers = x);
    }

    public bool AppendixCharacters
    {
        get => _options.AppendixCharacters;
        set => Choose(_options.AppendixCharacters, value, x => _options.AppendixCharacters = x);
    }

    public bool AppendixScenes
    {
        get => _options.AppendixScenes;
        set => Choose(_options.AppendixScenes, value, x => _options.AppendixScenes = x);
    }

    public bool AppendixNotes
    {
        get => _options.AppendixNotes;
        set => Choose(_options.AppendixNotes, value, x => _options.AppendixNotes = x);
    }

    public bool DoubleSided
    {
        get => _options.DoubleSided;
        set => Choose(_options.DoubleSided, value, x => _options.DoubleSided = x);
    }

    // Changes nothing about the pages.
    public bool OpenWhenSaved
    {
        get => _options.OpenWhenSaved;
        set => _options.OpenWhenSaved = value;
    }

    private void Choose<T>(T current, T chosen, Action<T> keep, [CallerMemberName] string? name = null)
    {
        if (chosen is null || EqualityComparer<T>.Default.Equals(current, chosen))
            return;

        keep(chosen);
        OnPropertyChanged(name);
        _ = SetPages();
    }

    // ───────────── The window ─────────────

    /// <summary>Takes the draft as it stands, written but not yet saved included.</summary>
    [RelayCommand]
    private async Task Open()
    {
        var story = page.EditPanel.CurrentItem;
        var draft = page.DraftsPanel.SelectedDraft;
        var canvas = page.CanvasPanel;
        if (story is null || draft is null)
            return;

        _options = settingsService.BookOptions;
        if (!bookService.Typefaces.Contains(_options.Typeface))
            _options.Typeface = bookService.Typefaces[0];

        _content = bookService.Gather(
            story.DisplayName,
            story.Image,
            canvas.Arrows.FirstOrDefault(x => x.From is StartCard)?.To as ChapterDto,
            canvas.Chapters,
            canvas.Scenes,
            canvas.Characters,
            canvas.Notes,
            canvas.Arrows.Select(x => (x.From, x.To)));
        Heading = $"{story.DisplayName}  ·  {draft.DisplayName}";

        _layout = null;
        Preview = null;
        PageIndex = 0;
        PageCount = 0;
        // Everything the window shows is new.
        OnPropertyChanged(string.Empty);
        IsOpen = true;

        await SetPages();
    }

    [RelayCommand]
    private void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        var saved = settingsService.SaveBookOptions(_options);
        if (!saved.Succeeded)
            Warn("Your choices weren't kept", saved.Reason ?? "The settings could not be written.");

        _setting++;
        _drawing++;
        _content = null;
        _layout = null;
        Preview = null;
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private Task PreviousPage()
    {
        PageIndex--;
        return Draw();
    }

    private bool CanGoBack() => PageIndex > 0;

    [RelayCommand(CanExecute = nameof(CanGoOn))]
    private Task NextPage()
    {
        PageIndex++;
        return Draw();
    }

    private bool CanGoOn() => PageIndex < PageCount - 1;

    [RelayCommand]
    private async Task Save()
    {
        if (_content is not { Chapters.Count: > 0 } content)
            return;

        var options = _options.Copy();
        var path = await fileDialogService.PickPdfToSave($"{FileName(content.Title)}.pdf");
        if (path is null)
            return;

        IsSaving = true;
        try
        {
            await Task.Run(() => Write(path, bookService.Compose(content, options).ToPdf()));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Most often the same PDF is still open in a viewer.
            Warn("Cannot save the PDF", ex.Message);
            return;
        }
        finally
        {
            IsSaving = false;
        }

        notificationManager.ShowSaved("PDF saved", path);
        if (options.OpenWhenSaved && !fileDialogService.Open(path))
            Warn("Cannot open the PDF", "It is saved, but this computer has nothing set to open it with.");

        Close();
    }

    // Written beside the file and then put in its place, so that a failure leaves what was there.
    private static void Write(string path, byte[] content)
    {
        var partial = path + ".partial";
        try
        {
            File.WriteAllBytes(partial, content);
            File.Move(partial, path, true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    private async Task SetPages()
    {
        if (_content is not { } content)
            return;

        var setting = ++_setting;
        var options = _options.Copy();
        var layout = content.Chapters.Count == 0 ? null : await Task.Run(() => bookService.Compose(content, options));
        if (setting != _setting)
            return;

        _layout = layout;
        PageCount = layout?.PageCount ?? 0;
        PageIndex = Math.Clamp(PageIndex, 0, Math.Max(0, PageCount - 1));
        await Draw();
    }

    private async Task Draw()
    {
        var drawing = ++_drawing;
        var (layout, index) = (_layout, PageIndex);
        if (layout is null)
        {
            Preview = null;
            return;
        }

        var png = await Task.Run(() => layout.RenderPage(index, PREVIEW_PIXELS));
        if (drawing != _drawing)
            return;

        Preview = new Bitmap(new MemoryStream(png));
    }

    private static string FileName(string title)
    {
        var name = string.Concat(title.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
        return name.Length > 0 ? name : "Book";
    }

    private static string Count(int count, string what) => $"{count:N0} {what}{(count == 1 ? "" : "s")}";

    private void Warn(string title, string message) =>
        notificationManager.Show(new Notification(title, message, NotificationType.Warning));
}

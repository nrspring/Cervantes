namespace Cervantes.Services.Export.Models;

/// <summary>How a book is to be set. Remembered from one PDF to the next.</summary>
public class BookOptions
{
    public string PageSize { get; set; } = BookPageSizes.SIX_BY_NINE;
    public string Typeface { get; set; } = "Garamond";
    public int TypeSize { get; set; } = 11;
    public string PageNumbers { get; set; } = BookPageNumbers.BOTTOM_CENTER;

    public bool TitlePage { get; set; } = true;
    public string? Author { get; set; }
    public bool CoverPicture { get; set; } = true;
    public bool Contents { get; set; } = true;
    public bool ChapterNumbers { get; set; } = true;
    public bool AppendixCharacters { get; set; }
    public bool AppendixScenes { get; set; }
    public bool AppendixNotes { get; set; }

    /// <summary>Wider margins at the binding, and every chapter starting on a right-hand page.</summary>
    public bool DoubleSided { get; set; }

    public string Ornament { get; set; } = BookOrnamentStyles.FLOURISH;
    public string Border { get; set; } = BookBorders.NONE;
    public bool DropCapitals { get; set; } = true;

    public bool OpenWhenSaved { get; set; } = true;

    public BookOptions Copy() => (BookOptions)MemberwiseClone();
}

/// <summary>A page size, in points: seventy-two to the inch.</summary>
public record BookPageSize(string Code, string Label, float Width, float Height);

public static class BookPageSizes
{
    public const string SIX_BY_NINE = "6x9";

    public static readonly IReadOnlyList<BookPageSize> All =
    [
        new("5x8", "5 × 8 in", 360, 576),
        new("5.5x8.5", "5.5 × 8.5 in", 396, 612),
        new(SIX_BY_NINE, "6 × 9 in", 432, 648),
        new("A5", "A5", 419.53f, 595.28f),
        new("Letter", "US Letter", 612, 792),
        new("A4", "A4", 595.28f, 841.89f)
    ];

    public static BookPageSize For(string? code) =>
        All.FirstOrDefault(x => x.Code == code) ?? All.First(x => x.Code == SIX_BY_NINE);
}

public static class BookPageNumbers
{
    public const string NONE = "None";
    public const string BOTTOM_CENTER = "BottomCenter";
    public const string BOTTOM_OUTER = "BottomOuter";
    public const string TOP_OUTER = "TopOuter";
}

/// <summary>What goes under a chapter's title, and between the parts of a chapter.</summary>
public static class BookOrnamentStyles
{
    public const string NONE = "None";
    public const string RULE = "Rule";
    public const string FLOURISH = "Flourish";
    public const string STARS = "Stars";
}

public static class BookBorders
{
    public const string NONE = "None";
    public const string FINE = "Fine";
    public const string CORNERED = "Cornered";
}

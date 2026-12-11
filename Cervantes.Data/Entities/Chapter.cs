using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Attributes;

namespace Cervantes.Data.Entities;

/// <summary>
/// A chapter of one draft of a story: its name and its text, with its own card on the canvas. Deleting the draft
/// deletes its chapters.
/// </summary>
[EntityRepository("CervantesContext")]
[EntityDto]
public class Chapter : ITimestamp, IHasId
{
    [Key]
    public int ChapterId { get; set; }

    public int DraftId { get; set; }

    /// <summary>
    /// The chapter this one was copied from, in the draft the new draft started from. Null for one that was not
    /// copied. Set when the copy is made; saving the chapter later leaves it alone.
    /// </summary>
    public int? SourceChapterId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>The chapter as written. Any length.</summary>
    public string? Text { get; set; }

    /// <summary>Where the chapter's card sits on the draft's canvas, from its top left corner. Never negative.</summary>
    public double CanvasX { get; set; }
    public double CanvasY { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => ChapterId;
}

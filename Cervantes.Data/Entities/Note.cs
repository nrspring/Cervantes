using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Attributes;

namespace Cervantes.Data.Entities;

/// <summary>
/// A note on one draft of a story: a name and some text, with its own card on the canvas. It can be attached to any
/// number of scenes, characters and chapters (see <see cref="NoteLink"/>), or to none. Deleting the draft deletes its
/// notes.
/// </summary>
[EntityRepository("CervantesContext")]
[EntityDto]
public class Note : ITimestamp, IHasId
{
    [Key]
    public int NoteId { get; set; }

    public int DraftId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>What the note says. Any length.</summary>
    public string? Text { get; set; }

    /// <summary>Where the note's card sits on the draft's canvas, from its top left corner. Never negative.</summary>
    public double CanvasX { get; set; }
    public double CanvasY { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => NoteId;
}

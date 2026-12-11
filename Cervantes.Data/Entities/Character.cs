using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Attributes;

namespace Cervantes.Data.Entities;

/// <summary>
/// A character in one draft of a story, with its own card on the canvas. Deleting the draft deletes its characters.
/// </summary>
[EntityRepository("CervantesContext")]
[EntityDto]
public class Character : ITimestamp, IHasId
{
    [Key]
    public int CharacterId { get; set; }

    public int DraftId { get; set; }

    /// <summary>
    /// The character this one was copied from, in the draft the new draft started from. Null for one that was not
    /// copied. Set when the copy is made; saving the character later leaves it alone.
    /// </summary>
    public int? SourceCharacterId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;
    public string? PhysicalDescription { get; set; }
    public string? SpeakingStyle { get; set; }
    public string? Mannerisms { get; set; }
    public string? Arc { get; set; }
    public string? Miscellaneous { get; set; }

    /// <summary>Where the character's card sits on the draft's canvas, from its top left corner. Never negative.</summary>
    public double CanvasX { get; set; }
    public double CanvasY { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => CharacterId;
}

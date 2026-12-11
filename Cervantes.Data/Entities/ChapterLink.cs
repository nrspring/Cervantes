using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;

namespace Cervantes.Data.Entities;

/// <summary>
/// A one-way arrow on the canvas, from one chapter to the chapter that follows it. Both are in the same draft. Deleting
/// either chapter deletes the arrow.
/// </summary>
[EntityRepository("CervantesContext")]
public class ChapterLink : ITimestamp, IHasId
{
    [Key]
    public int ChapterLinkId { get; set; }

    public int FromChapterId { get; set; }

    /// <summary>Which point on the card the arrow leaves from. See <see cref="Support.Constants.AnchorConstants"/>.</summary>
    public int FromAnchor { get; set; }

    public int ToChapterId { get; set; }
    public int ToAnchor { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => ChapterLinkId;
}

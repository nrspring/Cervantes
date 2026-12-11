using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;

namespace Cervantes.Data.Entities;

/// <summary>
/// Where a draft's story begins: the Start card on its canvas, and the arrow from it to the first chapter, if one is
/// drawn. A draft has one at most. Deleting the draft deletes it; deleting the chapter takes only the arrow.
/// </summary>
[EntityRepository("CervantesContext")]
public class StartNode : ITimestamp, IHasId
{
    [Key]
    public int StartNodeId { get; set; }

    public int DraftId { get; set; }

    /// <summary>Where the card sits on the draft's canvas, from its top left corner. Never negative.</summary>
    public double CanvasX { get; set; }
    public double CanvasY { get; set; }

    /// <summary>The chapter the arrow goes to. Null where there is no arrow, and the anchors then mean nothing.</summary>
    public int? ChapterId { get; set; }

    /// <summary>Which point on the card the arrow leaves from. See <see cref="Support.Constants.AnchorConstants"/>.</summary>
    public int FromAnchor { get; set; }
    public int ToAnchor { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => StartNodeId;
}

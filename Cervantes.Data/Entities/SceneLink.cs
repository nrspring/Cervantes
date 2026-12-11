using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;

namespace Cervantes.Data.Entities;

/// <summary>
/// A one-way arrow on the canvas, from one scene to the scene that follows it. Both are in the same draft. Deleting
/// either scene deletes the arrow.
/// </summary>
[EntityRepository("CervantesContext")]
public class SceneLink : ITimestamp, IHasId
{
    [Key]
    public int SceneLinkId { get; set; }

    public int FromSceneId { get; set; }

    /// <summary>Which point on the card the arrow leaves from. See <see cref="Support.Constants.AnchorConstants"/>.</summary>
    public int FromAnchor { get; set; }

    public int ToSceneId { get; set; }
    public int ToAnchor { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => SceneLinkId;
}

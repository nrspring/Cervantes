using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;

namespace Cervantes.Data.Entities;

/// <summary>
/// An arrow from a character to a scene the character is in. It only goes that way. Both are in the same draft, and
/// deleting either deletes the arrow.
/// </summary>
[EntityRepository("CervantesContext")]
public class CharacterLink : ITimestamp, IHasId
{
    [Key]
    public int CharacterLinkId { get; set; }

    public int CharacterId { get; set; }

    /// <summary>Which point on the card the arrow leaves from. See <see cref="Support.Constants.AnchorConstants"/>.</summary>
    public int FromAnchor { get; set; }

    public int SceneId { get; set; }
    public int ToAnchor { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => CharacterLinkId;
}

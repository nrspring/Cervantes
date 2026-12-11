using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Attributes;

namespace Cervantes.Data.Entities;

/// <summary>
/// One version of a story, with its own scenes. Every saved story has at least one. Deleting the story deletes its
/// drafts, and deleting a draft deletes its scenes.
/// </summary>
[EntityRepository("CervantesContext")]
[EntityDto]
public class Draft : ITimestamp, IHasId
{
    [Key]
    public int DraftId { get; set; }

    public int StoryId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// A frozen copy of a draft as it was when it was taken, not a draft to work in. It is never shown on the canvas;
    /// a new draft can be begun from it.
    /// </summary>
    public bool IsCheckpoint { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => DraftId;
}

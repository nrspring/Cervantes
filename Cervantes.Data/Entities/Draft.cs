using System.ComponentModel.DataAnnotations;
using NRS.Data.Sqlite.Attributes;
using NRS.Data.Sqlite.Interfaces;
using NRS.Mvvm.Attributes;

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

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => DraftId;
}

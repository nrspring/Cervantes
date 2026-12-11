using System.ComponentModel.DataAnnotations;
using Cervantes.Data.Sqlite.Attributes;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Mvvm.Attributes;
using Cervantes.Data.Support.Constants;
using Cervantes.Data.Support.Validation;

namespace Cervantes.Data.Entities;

/// <summary>A story being written.</summary>
[EntityRepository("CervantesContext")]
[EntityDto]
public class Story : ITimestamp, IHasId
{
    [Key]
    public int StoryId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    [Required]
    [ValidCode(typeof(StoryStatusConstants))]
    public string Status { get; set; } = StoryStatusConstants.STATUS_IDEA;

    /// <summary>A JPEG no larger than 1000 pixels in either dimension, or null.</summary>
    public byte[]? Image { get; set; }

    /// <summary>The user does not want spelling checked in this story. Off, so that a story has it unless asked not.</summary>
    public bool IsSpellCheckOff { get; set; }

    public DateTime InsertTimestamp { get; set; }
    public DateTime? UpdateTimestamp { get; set; }

    public int StandardizedId => StoryId;
}

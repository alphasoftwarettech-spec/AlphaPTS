using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class BlockDefinition
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string BlockName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}

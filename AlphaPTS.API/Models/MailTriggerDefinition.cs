using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class MailTriggerDefinition
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string TriggerKey { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public bool IsActive { get; set; }
    public int OrderIndex { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}

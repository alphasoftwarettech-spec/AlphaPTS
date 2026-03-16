using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class UserMailTriggerSetting
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string TriggerKey { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    [MaxLength(255)]
    public string? RecipientEmail { get; set; }

    public bool WithImages { get; set; }
    public int IntervalDays { get; set; }
    public TimeSpan EndTime { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}

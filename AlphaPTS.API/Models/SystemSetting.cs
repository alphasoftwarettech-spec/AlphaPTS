using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class SystemSetting
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string SettingKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? SettingValue { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? Category { get; set; }

    public DateTime? UpdatedDate { get; set; }
    public int? UpdatedBy { get; set; }
}

using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class ScenarioType
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ScenarioName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public int? Priority { get; set; }

    [MaxLength(7)]
    public string? Color { get; set; }

    public int DuplicateWindowMinutes { get; set; }
    public bool AllowExit { get; set; }
    public bool? RequireQuota { get; set; }
    public bool? RequireAccessGroup { get; set; }
    public bool? RequireApartment { get; set; }
    public bool? AutoOpenBarrier { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;
}

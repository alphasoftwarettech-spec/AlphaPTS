using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class AccessGroup
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string GroupName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public bool? AllowWeekends { get; set; }
    public bool? AllowMonday { get; set; }
    public bool? AllowTuesday { get; set; }
    public bool? AllowWednesday { get; set; }
    public bool? AllowThursday { get; set; }
    public bool? AllowFriday { get; set; }
    public bool? AllowSaturday { get; set; }
    public bool? AllowSunday { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public int? CreatedBy { get; set; }
    public TimeSpan? TimeSlotStart { get; set; }
    public TimeSpan? TimeSlotEnd { get; set; }
    public int? MaxVehicleCount { get; set; }
    public int? BlockId { get; set; }

    [MaxLength(50)]
    public string? UnitNumber { get; set; }
}

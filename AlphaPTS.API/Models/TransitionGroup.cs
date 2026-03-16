using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class TransitionGroup
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public int? MaxVehicleCount { get; set; }
    public int? SharedGroupId { get; set; }
    public bool IncludeInCapacity { get; set; }
    public bool IsHistorical { get; set; }

    [MaxLength(50)]
    public string? HistoricalType { get; set; }

    public DateTime? HistoricalStartDate { get; set; }
    public DateTime? HistoricalEndDate { get; set; }
    public bool ApplyExitHistoricalBlock { get; set; }
    public bool ApplyExitDayTimeControl { get; set; }

    [MaxLength(500)]
    public string? Info { get; set; }

    public bool ExitHistoricalBlock { get; set; }
    public bool ExitTimeControl { get; set; }
}

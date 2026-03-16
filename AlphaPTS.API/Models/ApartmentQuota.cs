using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class ApartmentQuota
{
    [Key]
    public int Id { get; set; }

    public int? ApartmentId { get; set; }

    [MaxLength(50)]
    public string? QuotaType { get; set; }

    public int? MaxEntries { get; set; }
    public int? CurrentEntries { get; set; }
    public DateTime? ResetDate { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public int? CreatedBy { get; set; }
    public bool? IsExitDateControlActive { get; set; }
    public bool? IsExitTimeControlActive { get; set; }
    public decimal? ChargePerVehicleOverQuota { get; set; }
    public bool? IsChargedUsingCommonRate { get; set; }
    public int? CommonApartmentId { get; set; }
    public bool? ExitAccessTimeExceededAlarmActive { get; set; }
    public bool? LanePassTimeExceededAlarmActive { get; set; }
    public bool? CanModifyCapacity { get; set; }
    public string? Notes { get; set; }
}

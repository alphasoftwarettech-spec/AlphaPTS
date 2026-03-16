using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class GuestVehicle
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string GuestName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ResidentName { get; set; } = string.Empty;

    public int TransitionGroupId { get; set; }
    public DateTime EntryDateTime { get; set; }
    public DateTime? EstimatedExitDateTime { get; set; }

    [MaxLength(50)]
    public string? Status { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int? CreatedBy { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public bool? BarrierOpened { get; set; }
    public int? CameraId { get; set; }

    [MaxLength(100)]
    public string? ExitUser { get; set; }

    public int? ExitCameraId { get; set; }

    [MaxLength(100)]
    public string? ExitCameraName { get; set; }

    [MaxLength(500)]
    public string? PassagePoints { get; set; }

    [MaxLength(50)]
    public string? LastAction { get; set; }

    [MaxLength(500)]
    public string? PlateImagePath { get; set; }

    [MaxLength(500)]
    public string? VehicleImagePath { get; set; }

    [MaxLength(100)]
    public string? VehicleModel { get; set; }

    [MaxLength(50)]
    public string? VehicleColor { get; set; }

    [MaxLength(100)]
    public string? VehicleBrand { get; set; }

    [MaxLength(100)]
    public string? GuestSurname { get; set; }

    [MaxLength(20)]
    public string? TcNo { get; set; }

    [MaxLength(50)]
    public string? Block { get; set; }

    [MaxLength(50)]
    public string? Apartment { get; set; }

    [MaxLength(100)]
    public string? ResidentSurname { get; set; }

    [MaxLength(50)]
    public string? PassType { get; set; }

    public int? VisitDuration { get; set; }

    [MaxLength(20)]
    public string? DurationUnit { get; set; }

    public bool? StopOnExit { get; set; }
    public bool? GuestCancelled { get; set; }
    public bool? DenyExitIfOvertime { get; set; }
}

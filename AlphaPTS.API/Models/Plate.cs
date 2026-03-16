using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models;

public class Plate
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;
    
    [MaxLength(50)]
    public string? PlateColor { get; set; }
    
    [MaxLength(50)]
    public string? PlateType { get; set; }
    
    [MaxLength(200)]
    public string? OwnerName { get; set; }
    
    [MaxLength(50)]
    public string? OwnerPhone { get; set; }
    
    [MaxLength(100)]
    public string? OwnerEmail { get; set; }
    
    [MaxLength(100)]
    public string? VehicleBrand { get; set; }
    
    [MaxLength(100)]
    public string? VehicleModel { get; set; }
    
    public int? VehicleBrandYear { get; set; }
    
    [MaxLength(50)]
    public string? VehicleType { get; set; }
    
    [MaxLength(50)]
    public string? VehicleColor { get; set; }
    
    [MaxLength(50)]
    public string? VehicleSize { get; set; }
    
    public float? VehicleLength { get; set; }
    
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    public int? CreatedBy { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    [MaxLength(200)]
    public string? OwnerResidentName { get; set; }
    
    public int? BlockId { get; set; }
    
    [MaxLength(20)]
    public string? ApartmentNumber { get; set; }
    
    [MaxLength(10)]
    public string? Gender { get; set; }
    
    public bool IsBlacklisted { get; set; } = false;
    public bool HasExcessivePassesAlarm { get; set; } = false;
    public bool IsAccessBlocked { get; set; } = false;
    
    public bool HasDateBasedAccess { get; set; } = false;
    public DateTime? AccessStartDate { get; set; }
    public DateTime? AccessEndDate { get; set; }
    
    [MaxLength(50)]
    public string VehicleStatus { get; set; } = "Belirsiz";
}


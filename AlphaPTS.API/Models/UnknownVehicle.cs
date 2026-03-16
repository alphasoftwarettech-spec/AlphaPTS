using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models;

public class UnknownVehicle
{
    [Key]
    public long Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;
    
    public DateTime FirstSeenTime { get; set; } = DateTime.Now;
    public DateTime LastSeenTime { get; set; } = DateTime.Now;
    public int SeenCount { get; set; } = 1;
    public int? CameraChannel { get; set; }
    
    [MaxLength(500)]
    public string? PlateImagePath { get; set; }
    
    [MaxLength(500)]
    public string? VehicleImagePath { get; set; }
    
    [MaxLength(100)]
    public string? VehicleColor { get; set; }
    
    [MaxLength(100)]
    public string? VehicleType { get; set; }
    
    public bool IsApproved { get; set; } = false;
    public int? ApprovedBy { get; set; }
    public DateTime? ApprovedTime { get; set; }
    
    [MaxLength(200)]
    public string? RejectionReason { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    [NotMapped]
    public DateTime FirstSeenDate
    {
        get => FirstSeenTime;
        set => FirstSeenTime = value;
    }
    
    [NotMapped]
    public DateTime LastSeenDate
    {
        get => LastSeenTime;
        set => LastSeenTime = value;
    }
    
    [NotMapped]
    public int OccurrenceCount
    {
        get => SeenCount;
        set => SeenCount = value;
    }
    
    [NotMapped]
    public string? ApprovedByString
    {
        get => ApprovedBy?.ToString();
        set => ApprovedBy = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }
    
    [NotMapped]
    public DateTime? ApprovedDate
    {
        get => ApprovedTime;
        set => ApprovedTime = value;
    }
}


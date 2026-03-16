using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Subscriber
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string? OwnerName { get; set; }
    
    [MaxLength(100)]
    public string? OwnerSurname { get; set; }
    
    [MaxLength(50)]
    public string? PhoneNumber { get; set; }
    
    [MaxLength(100)]
    public string? VehicleBrand { get; set; }
    
    [MaxLength(100)]
    public string? VehicleModel { get; set; }
    
    [MaxLength(50)]
    public string? VehicleColor { get; set; }
    
    [MaxLength(50)]
    public string? Block { get; set; }
    
    [MaxLength(50)]
    public string? Apartment { get; set; }
    
    [MaxLength(10)]
    public string? Gender { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    
    // Navigation Properties
    public virtual ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
    public virtual ICollection<Quota> Quotas { get; set; } = new List<Quota>();
}

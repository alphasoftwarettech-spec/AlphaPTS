using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models;

public class Blacklist
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;
    
    [MaxLength(200)]
    public string? Reason { get; set; }
    
    [MaxLength(500)]
    public string? Description { get; set; }
    
    public DateTime AddedDate { get; set; } = DateTime.Now;
    
    [MaxLength(100)]
    public string? AddedBy { get; set; }
    
    public int? AddedByUserId { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    [MaxLength(50)]
    public string? AlertType { get; set; }
    
    public bool NotifyOnDetection { get; set; } = true;
    
    [MaxLength(1000)]
    public string? Notes { get; set; }
}


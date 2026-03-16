using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Quota
{
    [Key]
    public int Id { get; set; }
    
    public int? SubscriberId { get; set; }
    
    [MaxLength(50)]
    public string? PlateNumber { get; set; }
    
    public int MonthlyEntries { get; set; } = 0;
    public int CurrentEntries { get; set; } = 0;
    public bool IsUnlimited { get; set; } = false;
    public DateTime? QuotaResetDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    // Navigation Property
    public virtual Subscriber? Subscriber { get; set; }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models;

public class SystemActivityLog
{
    [Key]
    public long Id { get; set; }
    
    public DateTime LogTime { get; set; } = DateTime.Now;
    
    [MaxLength(50)]
    public string? LogLevel { get; set; }
    
    [MaxLength(100)]
    public string? Category { get; set; }
    
    [MaxLength(200)]
    public string? Action { get; set; }
    
    public string? Message { get; set; }
    
    public string? Details { get; set; }
    
    [MaxLength(200)]
    public string? UserName { get; set; }
    
    public int? UserId { get; set; }
    
    [MaxLength(100)]
    public string? IpAddress { get; set; }
    
    [MaxLength(500)]
    public string? Url { get; set; }
    
    [MaxLength(50)]
    public string? HttpMethod { get; set; }
    
    public int? StatusCode { get; set; }
    
    public long? Duration { get; set; }
    
    public string? Exception { get; set; }
    
    public string? StackTrace { get; set; }
}


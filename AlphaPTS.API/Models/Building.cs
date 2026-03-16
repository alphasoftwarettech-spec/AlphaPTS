using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Building
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string BuildingCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string BuildingName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    public int? TotalFloors { get; set; }
    public int? TotalApartments { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public int? CreatedBy { get; set; }
}

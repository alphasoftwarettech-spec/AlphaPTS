using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Apartment
{
    [Key]
    public int Id { get; set; }

    public int? BuildingId { get; set; }

    [Required]
    [MaxLength(20)]
    public string ApartmentNumber { get; set; } = string.Empty;

    public int? Floor { get; set; }

    [MaxLength(50)]
    public string? ApartmentType { get; set; }

    [MaxLength(100)]
    public string? OwnerName { get; set; }

    [MaxLength(20)]
    public string? OwnerPhone { get; set; }

    [MaxLength(100)]
    public string? OwnerEmail { get; set; }

    public int? ResidentCount { get; set; }
    public int? MaxVehicles { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public int? CreatedBy { get; set; }
}

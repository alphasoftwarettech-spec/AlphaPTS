using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class CapacityGroup
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string GroupName { get; set; } = string.Empty;

    public int? TotalCapacity { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public bool? IsCapacityEnabled { get; set; }
}

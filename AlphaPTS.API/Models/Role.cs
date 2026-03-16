using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Role
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
}

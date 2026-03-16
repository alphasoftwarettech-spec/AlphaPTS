using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Permission
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string PermissionKey { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? Category { get; set; }

    public bool? IsActive { get; set; }
}

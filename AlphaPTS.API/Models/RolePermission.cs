using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class RolePermission
{
    [Key]
    public int Id { get; set; }

    public int? RoleId { get; set; }
    public int? PermissionId { get; set; }
    public bool? IsActive { get; set; }
}

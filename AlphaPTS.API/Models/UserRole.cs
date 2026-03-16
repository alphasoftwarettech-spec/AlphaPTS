using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class UserRole
{
    [Key]
    public int Id { get; set; }

    public int? UserId { get; set; }
    public int? RoleId { get; set; }
    public DateTime? AssignedDate { get; set; }
    public int? AssignedBy { get; set; }
    public bool? IsActive { get; set; }
}

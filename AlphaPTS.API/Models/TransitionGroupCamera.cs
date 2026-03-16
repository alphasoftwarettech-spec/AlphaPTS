using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class TransitionGroupCamera
{
    [Key]
    public int Id { get; set; }

    public int GroupId { get; set; }
    public int CameraId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
}

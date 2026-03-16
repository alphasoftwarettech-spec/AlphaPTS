using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class PlateTransitionGroup
{
    [Key]
    public int Id { get; set; }

    public int PlateId { get; set; }
    public int GroupId { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? AssignedDate { get; set; }
    public int? BlockId { get; set; }
    public int? ApartmentId { get; set; }
}

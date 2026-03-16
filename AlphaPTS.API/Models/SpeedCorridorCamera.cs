using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class SpeedCorridorCamera
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? KameraAdi { get; set; }
    [MaxLength(50)]
    public string? KameraIP { get; set; }
    public int? KameraID { get; set; }
    public int? HizLimiti { get; set; }
    [MaxLength(50)]
    public string? Yon { get; set; }
    public int? Mesafe { get; set; }
    public int? EslesmeKameraID { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class PlateTariffMapping
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    [MaxLength(50)]
    public string? TarifeAdi { get; set; }
    [MaxLength(150)]
    public string? BolumAdi { get; set; }
}

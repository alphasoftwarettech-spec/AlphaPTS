using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class CardTariffMapping
{
    [Key]
    public int Id { get; set; }
    [MaxLength(10)]
    public string? KartID { get; set; }
    [MaxLength(50)]
    public string? TarifeAdi { get; set; }
}

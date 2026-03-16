using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class PrepaidFee
{
    [Key]
    public int Id { get; set; }
    [MaxLength(100)]
    public string? TarifeAdi { get; set; }
    public int? Sure { get; set; }
    public decimal? Fiyat { get; set; }
    public decimal? KisiBasiUcret { get; set; }
    public int? YazarKasaPlu { get; set; }
    public string? Aciklama { get; set; }
}

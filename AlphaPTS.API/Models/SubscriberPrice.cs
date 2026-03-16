using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class SubscriberPrice
{
    [Key]
    public int Id { get; set; }
    public int? AboneId { get; set; }
    [MaxLength(50)]
    public string? TarifeAdi { get; set; }
    public decimal? Fiyat { get; set; }
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public DateTime? OdemeTarihi { get; set; }
    [MaxLength(50)]
    public string? OdemeTipiAdi { get; set; }
    [MaxLength(50)]
    public string? Operator { get; set; }
    public string? Aciklama { get; set; }
    public int? AylikGirisSayisi { get; set; }
    public int? MevcutGirisSayisi { get; set; }
    public bool? Sinirsiz { get; set; }
    public DateTime? KotaSifirlamaTarihi { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
}

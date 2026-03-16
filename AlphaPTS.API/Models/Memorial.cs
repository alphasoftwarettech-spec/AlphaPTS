using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class Memorial
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public DateTime? GirisTarihsaat { get; set; }
    public DateTime? CikisTarihsaat { get; set; }
    [MaxLength(50)]
    public string? GirisKamera { get; set; }
    [MaxLength(50)]
    public string? CikisKamera { get; set; }
    [MaxLength(50)]
    public string? TarifeAdi { get; set; }
    public decimal? Fiyat { get; set; }
    [MaxLength(50)]
    public string? OdemeTipi { get; set; }
    [MaxLength(50)]
    public string? Operator { get; set; }
    public string? Aciklama { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
    public bool? AboneMi { get; set; }
    [MaxLength(150)]
    public string? Sure { get; set; }
}

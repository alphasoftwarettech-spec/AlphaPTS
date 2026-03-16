using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class DebtorList
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public decimal? BorcTutari { get; set; }
    public DateTime? BorcTarihi { get; set; }
    [MaxLength(50)]
    public string? TarifeAdi { get; set; }
    public string? Aciklama { get; set; }
    public bool? Odendi { get; set; }
    public DateTime? OdemeTarihi { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
}

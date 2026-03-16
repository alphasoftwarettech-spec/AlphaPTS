using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class HgsTahsilat
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public DateTime? Tarihsaat { get; set; }
    public int? AboneID { get; set; }
    public int? GecisID { get; set; }
    [MaxLength(50)]
    public string? HGSOdemeReferansNo { get; set; }
    public decimal? Fiyat { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
    public bool? IslemOk { get; set; }
    public string? DataLog { get; set; }
}

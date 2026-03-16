using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class ValetParking
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public DateTime? GirisTarihi { get; set; }
    public DateTime? CikisTarihi { get; set; }
    public bool? CikisYapti { get; set; }
    [MaxLength(150)]
    public string? AdiSoyadi { get; set; }
    [MaxLength(50)]
    public string? Telefon { get; set; }
    [MaxLength(50)]
    public string? Bilgi { get; set; }
    public string? Notu { get; set; }
}

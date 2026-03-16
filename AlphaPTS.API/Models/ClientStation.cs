using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class ClientStation
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
    [MaxLength(100)]
    public string? LokasyonAdi { get; set; }
    [MaxLength(50)]
    public string? IpAdresi { get; set; }
    [MaxLength(50)]
    public string? MacAdresi { get; set; }
    public bool? Aktif { get; set; }
    public DateTime? SonSinyal { get; set; }
    [MaxLength(50)]
    public string? Versiyon { get; set; }
    [MaxLength(50)]
    public string? ClientTipi { get; set; }
}

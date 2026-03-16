using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class VersionInfo
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
    [MaxLength(50)]
    public string? Versiyon { get; set; }
    [MaxLength(100)]
    public string? LokasyonAdi { get; set; }
    public string? AktifKullanici { get; set; }
    public DateTime? BaslangicSaati { get; set; }
    public DateTime? ProgramUpTime { get; set; }
}

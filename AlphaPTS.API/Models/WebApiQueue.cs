using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class WebApiQueue
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? LokasyonID { get; set; }
    public DateTime? TarihSaat { get; set; }
    public bool? WebApiGonder { get; set; }
    public string? WebApiLink { get; set; }
    public string? WebApiData { get; set; }
    public string? WebApiIslemOkData { get; set; }
    [MaxLength(200)]
    public string? WebApiContentType { get; set; }
    public bool? WebApiGonderildi { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class SystemCode
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? KodTipi { get; set; }
    [MaxLength(100)]
    public string? KodDegeri { get; set; }
    [MaxLength(200)]
    public string? Aciklama { get; set; }
    public int? SiraIndex { get; set; }
    public bool? Aktif { get; set; }
}

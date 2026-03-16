using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class PaymentType
{
    [Key]
    public int Id { get; set; }
    [MaxLength(100)]
    public string? OdemeTipi { get; set; }
    public int? AsimdaUcretCiksin { get; set; }
}

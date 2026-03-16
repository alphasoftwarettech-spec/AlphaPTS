using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class SubscriberRefund
{
    [Key]
    public int Id { get; set; }
    public int? AboneId { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public decimal? IadeTutari { get; set; }
    public DateTime? IadeTarihi { get; set; }
    [MaxLength(50)]
    public string? Operator { get; set; }
    public string? Aciklama { get; set; }
}

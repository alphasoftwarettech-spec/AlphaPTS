using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class CentralPaymentExit
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string? Plaka { get; set; }
    public DateTime? IslemTarihsaat { get; set; }
    public DateTime? CikisTarihsaat { get; set; }
}

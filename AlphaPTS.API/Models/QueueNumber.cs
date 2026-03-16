using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class QueueNumber
{
    [Key]
    public int Id { get; set; }
    public decimal? SiraNo { get; set; }
}

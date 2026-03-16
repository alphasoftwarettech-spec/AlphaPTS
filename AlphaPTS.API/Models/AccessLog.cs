using System;
using AlphaPTS.API.Models;

namespace AlphaPTS.API.Models;

public class AccessLog
{
    public int Id { get; set; }
    public string PlateNumber { get; set; } = "";
    public DateTime EventTime { get; set; } = DateTime.Now;
    public int? CameraId { get; set; }
    public string Direction { get; set; } = "";
    public bool IsProcessed { get; set; } = false;
    public string Notes { get; set; } = "";
    
    // Foreign Keys
    public int? SubscriberId { get; set; }
    
    // Navigation Properties
    public virtual Subscriber? Subscriber { get; set; }
    public virtual Camera? Camera { get; set; }
}


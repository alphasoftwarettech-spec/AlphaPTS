using System;
using System.Collections.Generic;
using AlphaPTS.API.Models;

namespace AlphaPTS.API.Models;

public class Camera
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public int Port { get; set; } = 554;
    public string Location { get; set; } = "";
    public string Type { get; set; } = "Entry";
    public string Direction { get; set; } = "Entry";
    public int Channel { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public string HlsUrl { get; set; } = "";
    public string StreamUrl { get; set; } = "";

    public string Brand { get; set; } = "Dahua";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    public string HotKey { get; set; } = "";

    public int CameraId => Id;
    public string CameraName => Name;
    
    // Navigation Properties
    public virtual ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
}

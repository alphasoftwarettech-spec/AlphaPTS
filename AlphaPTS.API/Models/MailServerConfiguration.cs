using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models;

public class MailServerConfiguration
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string MailType { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string SmtpServer { get; set; } = string.Empty;

    public int SmtpPort { get; set; }

    [Required]
    [MaxLength(255)]
    public string SenderEmail { get; set; } = string.Empty;

    [Required]
    public string SenderPassword { get; set; } = string.Empty;

    public bool UseSslTls { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}

using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models
{
    public class KioskTerminal
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string TerminalCode { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Location { get; set; }

        [MaxLength(50)]
        public string? IpAddress { get; set; }

        [MaxLength(50)]
        public string? PosTerminalId { get; set; }

        [MaxLength(100)]
        public string? PrinterModel { get; set; }

        public bool IsOnline { get; set; } = false;

        public DateTime? LastHeartbeat { get; set; }

        public DateTime? InstallationDate { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}

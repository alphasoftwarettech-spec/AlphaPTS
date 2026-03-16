using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models
{
    /// <summary>
    /// License activation tracking
    /// Stores device information when license is activated
    /// </summary>
    [Table("LicenseActivations")]
    public class LicenseActivation
    {
        [Key]
        public int ActivationId { get; set; }

        [Required]
        [MaxLength(50)]
        public string LicenseKey { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string MachineIdHash { get; set; } = string.Empty;

        [MaxLength(256)]
        public string? InstallId { get; set; }

        [MaxLength(200)]
        public string? DeviceName { get; set; }

        [MaxLength(256)]
        public string? OsInfo { get; set; }

        [MaxLength(100)]
        public string? AppVersion { get; set; }

        [MaxLength(50)]
        public string? IPAddress { get; set; }

        public DateTime FirstActivatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime LastSyncedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? LastSyncAtUtc { get; set; }

        public DateTime? LastOnlineAtUtc { get; set; }

        public bool IsBlocked { get; set; } = false;

        [MaxLength(500)]
        public string? BlockReason { get; set; }
    }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models
{
    public class ParkingSession
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string PlateNumber { get; set; } = string.Empty;

        [Required]
        public DateTime EntryTime { get; set; }

        public DateTime? ExitTime { get; set; }

        public int DurationMinutes { get; set; } = 0;

        [MaxLength(500)]
        public string? EntryImagePath { get; set; }

        [MaxLength(500)]
        public string? ExitImagePath { get; set; }

        public int? EntryCameraId { get; set; }

        public int? ExitCameraId { get; set; }

        [Required]
        public int TariffId { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? CalculatedFee { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? PaidAmount { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal FinalFee { get; set; } = 0;

        [MaxLength(20)]
        public string PaymentStatus { get; set; } = "Pending";

        [MaxLength(50)]
        public string? PaymentMethod { get; set; }

        public DateTime? PaymentTime { get; set; }

        [MaxLength(50)]
        public string? ReceiptNumber { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal DiscountAmount { get; set; } = 0;

        public int? DiscountId { get; set; }

        [MaxLength(200)]
        public string? DiscountReason { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [ForeignKey("TariffId")]
        public ParkingTariff? Tariff { get; set; }
    }
}


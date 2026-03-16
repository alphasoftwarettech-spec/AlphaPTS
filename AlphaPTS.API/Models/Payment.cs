using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SessionId { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string PaymentStatus { get; set; } = "Pending";

        [MaxLength(100)]
        public string? TransactionId { get; set; }

        [MaxLength(50)]
        public string? POSTerminalId { get; set; }

        [MaxLength(4)]
        public string? CardLastFourDigits { get; set; }

        [MaxLength(50)]
        public string? ReceiptNumber { get; set; }

        [Required]
        public DateTime PaymentTime { get; set; }

        [MaxLength(50)]
        public string? ProcessedBy { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? RefundAmount { get; set; }

        public DateTime? RefundTime { get; set; }

        [MaxLength(500)]
        public string? RefundReason { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime PaymentDate { get => PaymentTime; set => PaymentTime = value; }

        public DateTime? RefundDate { get => RefundTime; set => RefundTime = value; }

        [ForeignKey("SessionId")]
        public ParkingSession? Session { get; set; }
    }
}


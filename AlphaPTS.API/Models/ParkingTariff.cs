using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models
{
    public class ParkingTariff
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Required]
        [MaxLength(20)]
        public string TariffType { get; set; } = "Hourly";

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal BasePrice { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? HourlyRate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? DailyRate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? WeeklyRate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? MonthlyRate { get; set; }

        public int FreeMinutes { get; set; } = 0;

        public int GracePeriodMinutes { get; set; } = 0;

        [Column(TypeName = "decimal(10,2)")]
        public decimal? MaxDailyFee { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? MaxDailyCharge { get; set; }

        public bool IsActive { get; set; } = true;

        [Required]
        public DateTime ValidFrom { get; set; }

        public DateTime? ValidTo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}


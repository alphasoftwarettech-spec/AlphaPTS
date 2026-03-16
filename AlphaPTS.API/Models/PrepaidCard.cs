using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaPTS.API.Models
{
    public class PrepaidCard
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string CardNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string CardType { get; set; } = "Amount";

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal InitialValue { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal RemainingValue { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? ActivationDate { get; set; }

        public DateTime? ExpiryDate { get; set; }

        [MaxLength(100)]
        public string? OwnerName { get; set; }

        [MaxLength(20)]
        public string? OwnerPhone { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}


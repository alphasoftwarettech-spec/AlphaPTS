using System;
using System.ComponentModel.DataAnnotations;

namespace AlphaPTS.API.Models
{
    public class Setting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string SettingKey { get; set; }

        [Required]
        public string SettingValue { get; set; }

        public string Key { get => SettingKey; set => SettingKey = value; }
        public string Value { get => SettingValue; set => SettingValue = value; }

        public string Category { get; set; } = "General";

        public string Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}


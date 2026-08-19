using System;
using System.ComponentModel.DataAnnotations;

namespace OfficeMealApp.Models
{
    public class MealCycle
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        public TimeSpan CutoffTime { get; set; } = new TimeSpan(10, 0, 0); // 10:00 AM default

        public decimal OfficeSubsidyPercentage { get; set; } = 50.0m; // 50% default

        public decimal KhalaBill { get; set; } = 0.0m; // Cook bill for the cycle

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficeMealApp.Models
{
    public class WeeklyMenu
    {
        [Key]
        public int Id { get; set; }

        public int MealCycleId { get; set; }
        [ForeignKey("MealCycleId")]
        public MealCycle? MealCycle { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        [StringLength(200)]
        public string LunchDish { get; set; } = string.Empty;

        [StringLength(200)]
        public string SpecialItems { get; set; } = string.Empty;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}

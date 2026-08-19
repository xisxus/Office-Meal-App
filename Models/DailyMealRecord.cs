using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficeMealApp.Models
{
    public class DailyMealRecord
    {
        [Key]
        public int Id { get; set; }

        public int MealCycleId { get; set; }
        [ForeignKey("MealCycleId")]
        public MealCycle? MealCycle { get; set; }

        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public User? User { get; set; }

        public DateTime Date { get; set; }

        [StringLength(50)]
        public string MealType { get; set; } = "Lunch";

        public bool IsActiveMeal { get; set; } = true; // true = eating, false = off

        public bool IsConfirmed { get; set; } = false; // Manager confirmed

        [StringLength(50)]
        public string OverriddenBy { get; set; } = "PatternDefault"; // Self, Manager, PatternDefault

        public int? LastModifiedById { get; set; }
        [ForeignKey("LastModifiedById")]
        public User? LastModifiedBy { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}

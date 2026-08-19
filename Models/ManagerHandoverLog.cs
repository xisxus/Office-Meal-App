using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficeMealApp.Models
{
    public class ManagerHandoverLog
    {
        [Key]
        public int Id { get; set; }

        public int MealCycleId { get; set; }
        [ForeignKey("MealCycleId")]
        public MealCycle? MealCycle { get; set; }

        public int FromUserId { get; set; }
        [ForeignKey("FromUserId")]
        public User? FromUser { get; set; }

        public int ToUserId { get; set; }
        [ForeignKey("ToUserId")]
        public User? ToUser { get; set; }

        public DateTime HandoverDate { get; set; } = DateTime.UtcNow;

        [StringLength(255)]
        public string Note { get; set; } = string.Empty;
    }
}

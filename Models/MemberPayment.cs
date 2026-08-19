using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficeMealApp.Models
{
    public enum PaymentType
    {
        Deposit,    // Advance deposit into wallet
        Settlement  // End of cycle settlement
    }

    public class MemberPayment
    {
        [Key]
        public int Id { get; set; }

        public int MealCycleId { get; set; }
        [ForeignKey("MealCycleId")]
        public MealCycle? MealCycle { get; set; }

        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public User? User { get; set; }

        public int AccountId { get; set; }
        [ForeignKey("AccountId")]
        public Account? Account { get; set; }

        public PaymentType PaymentType { get; set; } = PaymentType.Deposit;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public DateTime Date { get; set; } = DateTime.Today;

        [StringLength(255)]
        public string Note { get; set; } = string.Empty;

        public int RecordedById { get; set; }
        [ForeignKey("RecordedById")]
        public User? RecordedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

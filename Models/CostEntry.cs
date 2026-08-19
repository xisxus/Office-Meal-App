using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficeMealApp.Models
{
    public enum CostType
    {
        Bazar,
        Khala,
        Other
    }

    public class CostEntry
    {
        [Key]
        public int Id { get; set; }

        public int MealCycleId { get; set; }
        [ForeignKey("MealCycleId")]
        public MealCycle? MealCycle { get; set; }

        public CostType CostType { get; set; } = CostType.Bazar;

        public int? BazarItemId { get; set; }
        [ForeignKey("BazarItemId")]
        public BazarItemMaster? BazarItem { get; set; }

        [StringLength(100)]
        public string ItemName { get; set; } = string.Empty;

        [StringLength(50)]
        public string Category { get; set; } = "Bazar"; // Gas, Utensils, Repairs, Cleaning, Misc

        [StringLength(50)]
        public string QuantityUnit { get; set; } = string.Empty; // e.g. "5 kg", "2 L"

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public DateTime Date { get; set; } = DateTime.Today;

        public int AccountId { get; set; }
        [ForeignKey("AccountId")]
        public Account? Account { get; set; }

        [StringLength(500)]
        public string Note { get; set; } = string.Empty;

        [StringLength(255)]
        public string ReceiptFilePath { get; set; } = string.Empty;

        [StringLength(500)]
        public string ReceiptUrl { get; set; } = string.Empty;

        public int CreatedById { get; set; }
        [ForeignKey("CreatedById")]
        public User? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

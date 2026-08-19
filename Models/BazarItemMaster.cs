using System;
using System.ComponentModel.DataAnnotations;

namespace OfficeMealApp.Models
{
    public class BazarItemMaster
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(50)]
        public string Category { get; set; } = "Grocery";

        public bool IsUserAdded { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

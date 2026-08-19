using System;
using System.ComponentModel.DataAnnotations;

namespace OfficeMealApp.Models
{
    public enum UserRole
    {
        Admin,
        Manager,
        AssistantManager,
        Member
    }

    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string EmployeeId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Member;

        public bool IsMealEatingMember { get; set; } = true;

        public bool IsAssistantManager { get; set; } = false;

        public decimal WalletBalance { get; set; } = 0m;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

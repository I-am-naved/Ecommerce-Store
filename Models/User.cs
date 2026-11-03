using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace finalproject.Models
{
    public class User
    {
        public int Id { get; set; }

        [MaxLength(128)]
        public string? FirebaseUid { get; set; }

        [Required, MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        [Required, MaxLength(200)]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = "";

        [Required, MaxLength(20)]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = "";

        [Required, MaxLength(500)]
        [Display(Name = "Address")]
        public string Address { get; set; } = "";

        [Required, MaxLength(100)]
        [Display(Name = "Password")]
        public string Password { get; set; } = ""; // In production, this should be hashed

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastLoginAt { get; set; }

        public bool IsAdmin { get; set; } = false;

        // Navigation property for orders
        public List<Order> Orders { get; set; } = new List<Order>();
    }
}


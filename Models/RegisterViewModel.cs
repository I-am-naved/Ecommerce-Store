using System.ComponentModel.DataAnnotations;

namespace finalproject.Models
{
    public class RegisterViewModel
    {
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

        [Required, MinLength(6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = "";

        public string? RecaptchaToken { get; set; }
    }
}


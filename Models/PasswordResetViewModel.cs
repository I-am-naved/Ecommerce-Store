using System.ComponentModel.DataAnnotations;

namespace finalproject.Models;

public class PasswordResetViewModel
{
    [Required, EmailAddress]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = "";

    public string? RecaptchaToken { get; set; }
}

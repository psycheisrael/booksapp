using System.ComponentModel.DataAnnotations;
using Shelved.Web.Infrastructure;

namespace Shelved.Web.Models.ViewModels;

public class RegisterViewModel
{
    [Required, Display(Name = "Username")]
    [RegularExpression(ValidationPatterns.UserName, ErrorMessage = "Username must be 3–30 characters: letters, numbers, '.', '_' or '-'.")]
    public string UserName { get; set; } = string.Empty;

    [Required, Display(Name = "Display name")]
    [RegularExpression(ValidationPatterns.DisplayName, ErrorMessage = "Display name must be 2–50 characters and contain no special symbols.")]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [RegularExpression(ValidationPatterns.Password, ErrorMessage = "Password needs 8+ characters with an upper-case letter, a lower-case letter and a number.")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required, Display(Name = "Username or email"), StringLength(256)]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(100)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

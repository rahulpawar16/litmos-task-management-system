using System.ComponentModel.DataAnnotations;
using TaskManagement.Application.Common;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Users;

/// <summary>Shared rules for registration and admin user creation (contract: fullName 1-100, email, password policy).</summary>
internal static class UserInputValidator
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    private static readonly EmailAddressAttribute EmailRule = new();

    public static void Validate(ValidationErrors errors, string? fullName, string? email, string? password)
    {
        var name = fullName?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors.Add("fullName", "Full name is required.");
        }
        else if (name.Length > User.FullNameMaxLength)
        {
            errors.Add("fullName", $"Full name must be at most {User.FullNameMaxLength} characters.");
        }

        var mail = email?.Trim() ?? string.Empty;
        if (mail.Length == 0)
        {
            errors.Add("email", "Email is required.");
        }
        else if (mail.Length > User.EmailMaxLength || !EmailRule.IsValid(mail))
        {
            errors.Add("email", "A valid email of at most 256 characters is required.");
        }

        ValidatePassword(errors, password);
    }

    public static void ValidatePassword(ValidationErrors errors, string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            errors.Add("password", "Password is required.");
            return;
        }

        if (password.Length is < PasswordMinLength or > PasswordMaxLength)
        {
            errors.Add("password", $"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters.");
        }

        if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            errors.Add("password", "Password must contain an uppercase letter, a lowercase letter and a digit.");
        }
    }
}

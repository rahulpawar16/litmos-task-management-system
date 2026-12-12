using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Application.Auth;

/// <summary>
/// JWT settings bound from the "Jwt" configuration section. <see cref="SigningKey"/> is a secret:
/// supply it through user-secrets or an environment variable (Jwt__SigningKey), never source control.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 60;

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters.")]
    public string SigningKey { get; init; } = string.Empty;
}

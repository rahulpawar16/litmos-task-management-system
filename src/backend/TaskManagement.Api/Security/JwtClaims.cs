namespace TaskManagement.Api.Security;

/// <summary>Claim names used in issued tokens (inbound claim mapping is disabled, so names are kept as-is).</summary>
internal static class JwtClaims
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
    public const string TokenId = "jti";
}

namespace TaskManagement.Application.Auth;

/// <summary>Self-registration payload. Properties are nullable so missing fields yield field-level validation errors; any role is ignored.</summary>
public sealed record RegisterRequest(string? FullName, string? Email, string? Password);

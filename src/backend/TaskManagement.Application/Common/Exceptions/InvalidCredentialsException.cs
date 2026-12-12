namespace TaskManagement.Application.Common.Exceptions;

/// <summary>Login failed or the caller's identity is no longer valid. Maps to HTTP 401 <c>invalid_credentials</c>.</summary>
public sealed class InvalidCredentialsException(string message) : Exception(message);

namespace TaskManagement.Application.Common.Exceptions;

/// <summary>The caller's identity is missing or no longer valid. Maps to HTTP 401 <c>unauthorized</c>.</summary>
public sealed class UnauthorizedException(string message) : Exception(message);

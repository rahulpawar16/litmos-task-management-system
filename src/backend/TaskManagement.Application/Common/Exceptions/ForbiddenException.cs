namespace TaskManagement.Application.Common.Exceptions;

/// <summary>The caller is authenticated but not permitted to perform the action. Maps to HTTP 403.</summary>
public sealed class ForbiddenException(string message) : Exception(message);

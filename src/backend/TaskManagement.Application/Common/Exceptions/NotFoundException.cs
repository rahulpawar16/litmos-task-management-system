namespace TaskManagement.Application.Common.Exceptions;

/// <summary>The requested resource does not exist (or is soft-deleted). Maps to HTTP 404.</summary>
public sealed class NotFoundException(string message) : Exception(message);

namespace TaskManagement.Application.Common.Exceptions;

/// <summary>The request conflicts with current state (e.g., duplicate email). Maps to HTTP 409.</summary>
public sealed class ConflictException(string message) : Exception(message);

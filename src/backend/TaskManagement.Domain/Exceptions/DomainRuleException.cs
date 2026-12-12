namespace TaskManagement.Domain.Exceptions;

/// <summary>Raised when a domain invariant would be violated (e.g., deleting the default project).</summary>
public sealed class DomainRuleException(string message) : Exception(message);

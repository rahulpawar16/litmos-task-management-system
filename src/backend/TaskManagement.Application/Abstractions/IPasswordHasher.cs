namespace TaskManagement.Application.Abstractions;

/// <summary>Password hashing abstraction (ADR-014). Implementations must be salted and adaptive.</summary>
public interface IPasswordHasher
{
    /// <summary>Returns a self-describing hash suitable for storage. The plaintext is never stored or logged.</summary>
    string Hash(string password);

    /// <summary>Verifies a password against a stored hash in constant time.</summary>
    bool Verify(string passwordHash, string password);
}

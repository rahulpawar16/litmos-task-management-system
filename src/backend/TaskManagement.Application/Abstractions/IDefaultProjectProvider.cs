namespace TaskManagement.Application.Abstractions;

/// <summary>
/// Resolves the default project by its <c>IsDefault</c> flag. The project id is never hard-coded anywhere and is
/// never exposed to the frontend.
/// </summary>
public interface IDefaultProjectProvider
{
    /// <summary>
    /// Returns the id of the single default project.
    /// Throws <see cref="InvalidOperationException"/> when it is missing (a deployment/configuration error:
    /// run the seed command), never creating it implicitly.
    /// </summary>
    Task<int> GetDefaultProjectIdAsync(CancellationToken cancellationToken = default);
}

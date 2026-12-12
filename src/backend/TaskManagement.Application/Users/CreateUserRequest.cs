namespace TaskManagement.Application.Users;

public sealed record CreateUserRequest(string? FullName, string? Email, string? Password);

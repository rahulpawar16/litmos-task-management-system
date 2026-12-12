using TaskManagement.Application.Users;

namespace TaskManagement.Application.Auth;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, UserResponse User);

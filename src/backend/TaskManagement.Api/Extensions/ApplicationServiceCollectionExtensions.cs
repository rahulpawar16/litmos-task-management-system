using TaskManagement.Api.Security;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Tasks;
using TaskManagement.Application.Users;

namespace TaskManagement.Api.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    /// <summary>Registers application services and the request-scoped adapters (Application itself has no DI package).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddScoped<UserService>();
        services.AddScoped<AuthService>();
        services.AddScoped<TaskService>();
        return services;
    }
}

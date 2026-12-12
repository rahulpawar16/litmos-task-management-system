using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Abstractions;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Repositories;
using TaskManagement.Infrastructure.Persistence.Seeding;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers persistence, seeding and security services. Fails fast if ConnectionStrings:Default is missing.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Default is not configured. See docs/environment/Setup-Instructions.md.");

        services.AddDbContext<TaskManagementDbContext>(options => options
            .UseSqlServer(connectionString)
            // Task and Project both have soft-delete filters and Task->Project is required. A default project can never be
            // soft-deleted (domain guard + CK_Projects_Default_NotDeleted + trigger), so the interaction EF warns about
            // cannot hide a task's required project.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

        services.AddMemoryCache();
        services.TryAddSingletonTimeProvider();

        services.Configure<DefaultProjectOptions>(configuration.GetSection(DefaultProjectOptions.SectionName));
        services.Configure<BootstrapAdminOptions>(configuration.GetSection(BootstrapAdminOptions.SectionName));
        services.Configure<DemoSeedOptions>(configuration.GetSection(DemoSeedOptions.SectionName));

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IDefaultProjectProvider, DefaultProjectProvider>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ISummaryReader, SummaryReader>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ReferenceDataSeeder>();
        services.AddScoped<DemoDataSeeder>();
        services.AddScoped<DatabaseInitializer>();
        return services;
    }

    private static void TryAddSingletonTimeProvider(this IServiceCollection services) =>
        services.AddSingleton(TimeProvider.System);
}

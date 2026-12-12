using TaskManagement.Infrastructure.Persistence.Seeding;

namespace TaskManagement.Api;

/// <summary>
/// One-shot operator commands run instead of the web host: <c>--migrate</c> and <c>--seed [--demo]</c>.
/// They are never triggered by normal application start.
/// </summary>
internal static class DatabaseCommands
{
    public static bool IsDatabaseCommand(string[] args) =>
        args.Contains("--migrate") || args.Contains("--seed");

    public static async Task RunAsync(WebApplication app, string[] args)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();

        if (args.Contains("--migrate"))
        {
            await initializer.MigrateAsync();
        }

        if (args.Contains("--seed"))
        {
            // Demo data (sample users/tasks) is development-only and must be requested explicitly.
            var demo = args.Contains("--demo");
            if (demo && !app.Environment.IsDevelopment())
            {
                throw new InvalidOperationException("--demo is only allowed in the Development environment.");
            }

            var credentials = await initializer.SeedAsync(demo);
            if (credentials.Count > 0)
            {
                WriteCredentialsFile(app, credentials);
            }
        }
    }

    // Generated demo passwords go to a git-ignored file, never to logs or the console.
    private static void WriteCredentialsFile(WebApplication app, IReadOnlyList<GeneratedCredential> credentials)
    {
        var relative = app.Configuration["Seed:CredentialsFile"] ?? ".local/dev-seed-credentials.txt";
        var path = Path.GetFullPath(relative, app.Environment.ContentRootPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var lines = new List<string> { "# Development demo credentials (generated, git-ignored). Never reuse elsewhere." };
        lines.AddRange(credentials.Select(c => $"{c.Email} | {c.Role} | {c.Password}"));
        File.AppendAllLines(path, lines);

        app.Logger.LogInformation("Wrote {Count} generated demo credential(s) to {Path}.", credentials.Count, path);
    }
}

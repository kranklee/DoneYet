using DoneYet.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace DoneYet.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var seed = configuration.GetValue("Database:Seed", true);
        const int maxAttempts = 10;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var created = await db.Database.EnsureCreatedAsync();
                logger.LogInformation(created ? "Database schema created." : "Database schema already exists.");

                if (seed)
                {
                    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
                    await DbSeeder.SeedAsync(db, hasher);
                }
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}/{Max}): {Message}", attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}

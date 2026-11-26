
using KABILIN.Data;
using KABILIN.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KABILIN.Services
{
    public static class DbSeeder
    {
        /// <summary>
        /// Applies pending migrations and creates or resets the configured administrator.
        /// </summary>
        public static async Task InitialiseAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("DbSeeder");

            await db.Database.MigrateAsync();

            var email = config["SeedAdmin:Email"]?.Trim().ToLowerInvariant();
            var password = config["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "SeedAdmin is not configured; no administrator account was created.");
                return;
            }

            var existingAdmin = await db.Users
                .FirstOrDefaultAsync(u => u.EmailAddress == email);

            if (existingAdmin != null)
            {
                logger.LogWarning(
                    "SeedAdmin account found. Email: {Email}, Role: {Role}",
                    existingAdmin.EmailAddress,
                    existingAdmin.Role);

                if (existingAdmin.Role == AppRoles.Admin)
                {
                    existingAdmin.PasswordHash =
                        hasher.HashPassword(existingAdmin, password);

                    existingAdmin.IsActive = true;
                    existingAdmin.MustChangePassword = true;

                    await db.SaveChangesAsync();

                    logger.LogWarning(
                        "Updated the existing administrator password.");

                    return;
                }

                logger.LogWarning(
                    "The configured email belongs to an account that is not an administrator.");
                return;
            }

            var admin = new User
            {
                FirstName = config["SeedAdmin:FirstName"] ?? "KABILIN",
                LastName = config["SeedAdmin:LastName"] ?? "Administrator",
                ContactNum = "N/A",
                EmailAddress = email,
                Address = "KABILIN Office",
                City = "Cebu City",
                Role = AppRoles.Admin,
                IsActive = true,
                MustChangePassword = true
            };

            admin.PasswordHash = hasher.HashPassword(admin, password);

            db.Users.Add(admin);
            await db.SaveChangesAsync();

            logger.LogWarning(
                "Seeded initial administrator {Email}. Change this password before production deployment.",
                email);
        }
    }
}

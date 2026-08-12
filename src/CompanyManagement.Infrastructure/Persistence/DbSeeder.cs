using CompanyManagement.Application.Abstractions;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CompanyManagement.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        IPasswordHasher hasher,
        IConfiguration cfg,
        ILogger? logger = null)
    {
        // Migrasiya yaradılmayıbsa (ilk klondan sonra) sxem birbaşa yaradılır.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var email = cfg["Seed:AdminEmail"] ?? "admin@company.local";
        var initial = cfg["Seed:AdminPassword"]
                      ?? throw new InvalidOperationException(
                          "Seed:AdminPassword təyin edilməyib. " +
                          "dotnet user-secrets set \"Seed:AdminPassword\" \"<şifrə>\"");

        var admin = new AppUser
        {
            Email = email,
            PasswordHash = hasher.Hash(initial),
            Role = UserRole.Admin,
            PasswordChangedAt = DateTime.UtcNow,
            MustChangePassword = true,   // ilk girişdən sonra dəyişməlidir
            IsActive = true
        };

        db.Users.Add(admin);
        await db.SaveChangesAsync();

        logger?.LogInformation("İlkin admin hesabı yaradıldı: {Email}", email);
    }
}

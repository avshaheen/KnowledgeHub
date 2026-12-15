using KnowledgeHub.Application.Services;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KnowledgeHub.Application.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>
    /// Code-first: creates the database (if missing), the pgvector extension and all tables,
    /// by applying the EF Core migrations from KnowledgeHub.DataAccess/Migrations.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!dbContext.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No migrations found. In Package Manager Console run: Add-Migration InitialCreate " +
                "(Default project: KnowledgeHub.DataAccess, Startup project: KnowledgeHub.Application)");
        }

        await dbContext.Database.MigrateAsync();

        // The "vector" type may have just been created: tell Npgsql to reload its list of types.
        if (dbContext.Database.GetDbConnection() is NpgsqlConnection connection)
        {
            await connection.OpenAsync();
            await connection.ReloadTypesAsync();
            await connection.CloseAsync();
        }
    }

    /// <summary>Adds the demo users (DemoUsers.cs) when the Users table is empty. Called only in Development.</summary>
    public static async Task SeedDemoUsersAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        if (await dbContext.Users.AnyAsync())
        {
            return;
        }

        foreach (var (email, fullName, role, department) in DemoUsers.All)
        {
            dbContext.Users.Add(new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                FullName = fullName,
                Role = role,
                Department = department,
                PasswordHash = passwordHasher.Hash(DemoUsers.Password),
                CreatedAt = DateTime.UtcNow,
            });
        }

        await dbContext.SaveChangesAsync();
        app.Logger.LogInformation("Created {Count} demo users (password: {Password})", DemoUsers.All.Length, DemoUsers.Password);
    }
}

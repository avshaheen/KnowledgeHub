using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.DataAccess;

/// <summary>
/// The EF Core database context (code-first).
/// Tables are described in the EntityConfigurations folder.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Turns on the pgvector extension in PostgreSQL ("CREATE EXTENSION vector").
        modelBuilder.HasPostgresExtension("vector");

        // Loads every IEntityTypeConfiguration class from this project.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

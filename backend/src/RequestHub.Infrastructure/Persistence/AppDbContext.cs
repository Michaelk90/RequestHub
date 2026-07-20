using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence;

/// <summary>
/// The EF Core unit of work. Primary-constructor syntax (C# 12) receives the
/// options DI configured in Program.cs.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Discover and apply every IEntityTypeConfiguration in this assembly.
        // Keeps mapping out of the DbContext and next to nothing here as the model grows.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

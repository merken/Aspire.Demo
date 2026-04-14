using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.SqlServer;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var entityTypeConfiguration = new EntityTypeConfigurations();
        modelBuilder.ApplyConfiguration<User>(entityTypeConfiguration);
        modelBuilder.ApplyConfiguration<Location>(entityTypeConfiguration);
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Location> Locations { get; set; } = null!;
}

using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.SqlServer;

public class EntityTypeConfigurations :
    IEntityTypeConfiguration<User>,
    IEntityTypeConfiguration<Location>
{
    internal const string Schema = "App";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", Schema);
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .ValueGeneratedNever();
        builder.Property(p => p.Username)
            .HasMaxLength(255);
        builder.Property(p => p.FirstName)
            .HasMaxLength(255);
        builder.Property(p => p.LastName)
            .HasMaxLength(255);
    }

    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Locations", Schema);
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .ValueGeneratedNever();
        builder.Property(p => p.Name)
            .HasMaxLength(255);
        builder.Property(p => p.IsActive)
            .HasColumnType("bit");
    }
}
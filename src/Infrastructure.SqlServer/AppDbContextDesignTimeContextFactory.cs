using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.SqlServer;

public class AppDbContextDesignTimeContextFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        IConfigurationBuilder builder = new ConfigurationBuilder()
            .AddJsonFile("appsettings.migrations.json", optional: false, reloadOnChange: false);
        IConfigurationRoot configuration = builder.Build();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var dbOptions = new SqlServerConfig();

        configuration.Bind(SqlServerConfig.SectionName, dbOptions);

        optionsBuilder.UseSqlServer(dbOptions.ConnectionString,
            o => o.MigrationsHistoryTable(
                tableName: HistoryRepository.DefaultTableName,
                schema: EntityTypeConfigurations.Schema));

        return new AppDbContext(optionsBuilder.Options);
    }
}
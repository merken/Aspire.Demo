namespace Infrastructure.SqlServer;

public class SqlServerConfig
{
    public string ConnectionString { get; set; }

    public const string SectionName = "SqlServer";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new ArgumentException("ConnectionString is required");
        }
    }
}
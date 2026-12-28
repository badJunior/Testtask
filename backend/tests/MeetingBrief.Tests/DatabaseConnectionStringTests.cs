using MeetingBrief.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace MeetingBrief.Tests;

public sealed class DatabaseConnectionStringTests
{
    [Fact]
    public void FromDatabaseUrl_ParsesPostgresUri()
    {
        var result = DatabaseConnectionString.FromDatabaseUrl(
            "postgresql://meeting:p%40ss@db.example.com:6543/meeting_brief?sslmode=require");

        Assert.Contains("Host=db.example.com", result);
        Assert.Contains("Port=6543", result);
        Assert.Contains("Database=meeting_brief", result);
        Assert.Contains("Username=meeting", result);
        Assert.Contains("Password=p@ss", result);
        Assert.Contains("SSL Mode=Require", result);
    }

    [Fact]
    public void FromDatabaseUrl_WithoutPort_UsesDefaultPostgresPort()
    {
        var result = DatabaseConnectionString.FromDatabaseUrl("postgres://meeting:secret@localhost/meeting_brief");

        Assert.Contains("Port=5432", result);
        Assert.Contains("Database=meeting_brief", result);
    }

    [Fact]
    public void Resolve_PrefersDatabaseUrlOverConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgres://meeting:secret@db:5432/from_url",
                ["ConnectionStrings:Default"] = "Host=other;Database=from_connection_string"
            })
            .Build();

        var result = DatabaseConnectionString.Resolve(configuration);

        Assert.Contains("Database=from_url", result);
    }

    [Fact]
    public void Resolve_WhenNothingIsConfigured_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.Throws<InvalidOperationException>(() => DatabaseConnectionString.Resolve(configuration));
    }
}

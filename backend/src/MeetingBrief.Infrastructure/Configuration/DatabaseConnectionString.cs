using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MeetingBrief.Infrastructure.Configuration;

/// <summary>
/// Resolves the PostgreSQL connection string from either a standard
/// DATABASE_URL (postgres://user:password@host:port/db) or a regular Npgsql
/// connection string in ConnectionStrings:Default. The first form is what
/// most managed hosting providers inject into an application.
/// </summary>
public static class DatabaseConnectionString
{
    public static string Resolve(IConfiguration configuration)
    {
        var databaseUrl = configuration["DATABASE_URL"];
        if (!string.IsNullOrWhiteSpace(databaseUrl))
        {
            return FromDatabaseUrl(databaseUrl);
        }

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        throw new InvalidOperationException(
            "Не задана строка подключения к PostgreSQL. Укажите DATABASE_URL или ConnectionStrings__Default.");
    }

    public static string FromDatabaseUrl(string databaseUrl)
    {
        var value = databaseUrl.Trim();

        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            // Already an Npgsql-style connection string.
            return value;
        }

        var uri = new Uri(value);
        var credentials = Uri.UnescapeDataString(uri.UserInfo).Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')),
            Username = credentials.Length > 0 ? credentials[0] : string.Empty,
            Password = credentials.Length > 1 ? credentials[1] : string.Empty
        };

        foreach (var pair in ParseQuery(uri.Query))
        {
            if (pair.Key.Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(pair.Value, ignoreCase: true, out var sslMode))
            {
                builder.SslMode = sslMode;
            }
        }

        return builder.ConnectionString;
    }

    private static IEnumerable<KeyValuePair<string, string>> ParseQuery(string query)
    {
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            yield return new KeyValuePair<string, string>(
                Uri.UnescapeDataString(pair[0]),
                pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : string.Empty);
        }
    }
}

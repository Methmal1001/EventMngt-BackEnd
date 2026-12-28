using Microsoft.Extensions.Configuration;

namespace EventMngt.Infrastructure.Persistence;

/// <summary>
/// Picks the database the API talks to. One switch in appsettings.json:
/// <c>"Database": { "UseTestDatabase": true }</c> uses <c>ConnectionStrings:EventDbTest</c> (Event_DB_Tests),
/// <c>false</c> uses <c>ConnectionStrings:EventDb</c> (Event_DB, the live database).
/// </summary>
public static class DatabaseSelector
{
    public const string SwitchKey = "Database:UseTestDatabase";
    public const string LiveName = "EventDb";
    public const string TestName = "EventDbTest";

    public static bool UsesTestDatabase(IConfiguration configuration) => configuration.GetValue(SwitchKey, false);

    public static string ConnectionName(IConfiguration configuration) => UsesTestDatabase(configuration) ? TestName : LiveName;

    public static string ConnectionString(IConfiguration configuration)
    {
        var name = ConnectionName(configuration);
        var value = configuration.GetConnectionString(name);
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Connection string '{name}' is missing ({SwitchKey} is {UsesTestDatabase(configuration).ToString().ToLowerInvariant()}).")
            : value;
    }
}

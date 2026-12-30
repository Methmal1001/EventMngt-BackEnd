using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace EventMngt.Tests.Integration;

/// <summary>
/// Runs the real API against a throwaway SQL Server database (default Event_DB_Integration_Tests on the local SQLEXPRESS,
/// kept apart from Event_DB_Tests, which the running API uses while Database:UseTestDatabase is true).
/// Override with the EVENTMNGT_TEST_DB environment variable. The database is dropped and re-created for each run.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DemoPassword = "demo1234";
    public const string AdminPassword = "velora123";

    public static readonly string ConnectionString = Environment.GetEnvironmentVariable("EVENTMNGT_TEST_DB")
        ?? @"Server=ISDU02\SQLEXPRESS;Database=Event_DB_Integration_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public static readonly string ProofFolder = Path.Combine(Path.GetTempPath(), "eventmngt-test-slips");

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:UseTestDatabase", "false");
        builder.UseSetting("ConnectionStrings:EventDb", ConnectionString);
        builder.UseSetting("Seed:MigrateOnStartup", "true");
        builder.UseSetting("Seed:DemoData", "true");
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoPassword", DemoPassword);
        builder.UseSetting("Logging:Database:Enabled", "false");
        builder.UseSetting("Swagger:Enabled", "true");
        // Slips from test runs go to a temp folder, never the real ScanDocs folder
        builder.UseSetting("Payments:ProofStoragePath", ProofFolder);
        builder.UseSetting("RateLimiting:GlobalPerMinute", "100000");
        builder.UseSetting("RateLimiting:AuthPerMinute", "100000");
        builder.UseSetting("RateLimiting:FormsPerMinute", "100000");
    }

    public async Task InitializeAsync()
    {
        var csb = new SqlConnectionStringBuilder(ConnectionString);
        if (!csb.InitialCatalog.EndsWith("_Tests", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to drop a database whose name doesn't end in _Tests.");
        var db = csb.InitialCatalog;
        csb.InitialCatalog = "master";
        await using var conn = new SqlConnection(csb.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"IF DB_ID(N'{db}') IS NOT NULL BEGIN ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}]; END";
        await cmd.ExecuteNonQueryAsync();
        // Slip numbers restart with the fresh database, so last run's files would collide with this run's names
        if (Directory.Exists(ProofFolder)) Directory.Delete(ProofFolder, recursive: true);
        _ = Server; // start the host: migrates and seeds the fresh database
    }

    public new Task DisposeAsync() => Task.CompletedTask;

    public async Task<HttpClient> ClientForAsync(string email, string password)
    {
        var client = CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("data").GetProperty("accessToken").GetString());
        return client;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

public static class HttpExtensions
{
    public static async Task<JsonElement> DataAsync(this HttpResponseMessage res)
    {
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("data");
    }
}

using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace EventMngt.Tests.Integration;

/// <summary>
/// Runs the real API against the test database, Event_DB_Tests (the one the API uses while Database:UseTestDatabase is true).
/// The live database (Event_DB) is never used. Override with the EVENTMNGT_TEST_DB environment variable.
/// The database is not dropped or reset: tests make their own accounts (e2e-…@example.com) and, at the end of the run,
/// soft-delete (IsActiveStatus = 0) everything they created, so data you entered by hand is left alone.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DemoPassword = "demo1234";
    public const string AdminPassword = "velora123";
    public const string TestPassword = "Passw0rd!x";

    public static readonly string ConnectionString = Environment.GetEnvironmentVariable("EVENTMNGT_TEST_DB")
        ?? @"Server=ISDU02\SQLEXPRESS;Database=Event_DB_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public static readonly string ProofFolder = Path.Combine(Path.GetTempPath(), "eventmngt-test-slips");

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>Delete endpoints to call as admin when the run ends; lower order runs first (reviews, bookings, listings, then vendors and accounts).</summary>
    private readonly ConcurrentBag<(int Order, string Url)> _cleanup = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:UseTestDatabase", "true");
        builder.UseSetting("ConnectionStrings:EventDbTest", ConnectionString);
        // Applies pending migrations; seeding only adds what is missing (demo accounts are never reset)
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

    public Task InitializeAsync()
    {
        var db = new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;
        if (!db.EndsWith("_Tests", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Tests only run against a test database (name ending in _Tests), not '{db}'.");
        _ = Server; // start the host: migrates and seeds what is missing
        return Task.CompletedTask;
    }

    /// <summary>Soft-deletes what the tests created. Best effort: a clean-up that fails is reported but doesn't fail the run.</summary>
    public new async Task DisposeAsync()
    {
        if (_cleanup.IsEmpty) return;
        var admin = await ClientForAsync("admin@velora.lk", AdminPassword);
        foreach (var (_, url) in _cleanup.OrderBy(c => c.Order))
        {
            var res = await admin.PostAsJsonAsync(url, new { reason = "Automated test clean-up" });
            if (!res.IsSuccessStatusCode && res.StatusCode != System.Net.HttpStatusCode.NotFound)
                Console.WriteLine($"Test clean-up {url} returned {(int)res.StatusCode}");
        }
    }

    public void CleanUpReview(Guid id) => _cleanup.Add((1, $"/api/v1/reviews/{id}/delete"));
    public void CleanUpBooking(Guid id) => _cleanup.Add((2, $"/api/v1/bookings/{id}/delete"));
    public void CleanUpListing(Guid id) => _cleanup.Add((3, $"/api/v1/listings/{id}/delete"));
    public void CleanUpVendor(Guid id) => _cleanup.Add((4, $"/api/v1/admin/vendors/{id}/delete"));
    public void CleanUpUser(Guid id) => _cleanup.Add((5, $"/api/v1/admin/users/{id}/delete"));

    /// <summary>Registers a new account for this run (soft-deleted when the run ends) and returns a client signed in as it.</summary>
    public async Task<TestAccount> RegisterAsync(string role = "customer", string? name = null, string? phone = null)
    {
        var client = CreateClient();
        var email = $"e2e-{Guid.NewGuid():N}@example.com";
        name ??= $"Test {role} {Guid.NewGuid().ToString()[..6]}";
        var res = await client.PostAsJsonAsync("/api/v1/auth/register", new { name, email, password = TestPassword, phoneNumber = phone, role });
        if (res.StatusCode != System.Net.HttpStatusCode.Created) throw new InvalidOperationException($"Register failed: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}");
        var data = await res.DataAsync();
        var userId = data.GetProperty("user").GetProperty("id").GetGuid();
        CleanUpUser(userId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.GetProperty("accessToken").GetString());
        return new TestAccount(client, userId, email, name, phone, data);
    }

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

public sealed record TestAccount(HttpClient Client, Guid UserId, string Email, string Name, string? Phone, JsonElement Auth);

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

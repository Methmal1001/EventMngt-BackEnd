using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EventMngt.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Login_with_wrong_password_returns_401_envelope()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email = "customer@velora.lk", password = "wrong-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.True(res.Headers.Contains("X-Correlation-ID"));
    }

    [Fact]
    public async Task Invalid_body_returns_field_errors()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/register", new { name = "", email = "nope", password = "1", role = "customer" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_revokes_the_session()
    {
        var client = factory.CreateClient();
        var email = $"refresh{Guid.NewGuid():N}@example.com";
        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "Refresh Tester", email, password = "Passw0rd!x", role = "customer" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var first = (await reg.DataAsync()).GetProperty("refreshToken").GetString();

        var r1 = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = first });
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var second = (await r1.DataAsync()).GetProperty("refreshToken").GetString();
        Assert.NotEqual(first, second);

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = first });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        var afterReuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = second });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Closing_an_account_ends_its_tokens_at_once()
    {
        var client = factory.CreateClient();
        var email = $"close{Guid.NewGuid():N}@example.com";
        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "Close Tester", email, password = "Passw0rd!x", role = "customer" });
        var token = (await reg.DataAsync()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        var close = await client.PostAsJsonAsync("/api/v1/me/close-account", new { password = "Passw0rd!x", confirm = "DELETE" });
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_use_admin_endpoints()
    {
        var client = await factory.ClientForAsync("customer@velora.lk", ApiFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/stats")).StatusCode);
    }
}

[Collection(ApiCollection.Name)]
public sealed class SoftDeleteTests(ApiFactory factory)
{
    [Fact]
    public async Task Post_delete_hides_the_row_and_admin_can_restore_it()
    {
        var customer = await factory.ClientForAsync("customer@velora.lk", ApiFactory.DemoPassword);
        var admin = await factory.ClientForAsync("admin@velora.lk", ApiFactory.AdminPassword);
        var categories = await (await customer.GetAsync("/api/v1/categories")).DataAsync();
        var categoryId = categories[0].GetProperty("id").GetGuid();

        var created = await customer.PostAsJsonAsync("/api/v1/events", new { name = "Soft delete test", categoryId, eventDate = "2027-06-01", location = "Kandy", budget = 1000, guests = 10 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.DataAsync()).GetProperty("id").GetGuid();

        var deleted = await customer.PostAsJsonAsync($"/api/v1/events/{id}/delete", new { reason = "test" });
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await customer.GetAsync($"/api/v1/events/{id}")).StatusCode);

        // The row is still in the table, only switched off.
        await using (var conn = new Microsoft.Data.SqlClient.SqlConnection(ApiFactory.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT IsActiveStatus FROM CustomerEvents WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            Assert.Equal(false, await cmd.ExecuteScalarAsync());
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/v1/admin/restore/event/{id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync($"/api/v1/events/{id}")).StatusCode);
    }

    [Fact]
    public async Task Http_delete_is_not_supported()
    {
        var customer = await factory.ClientForAsync("customer@velora.lk", ApiFactory.DemoPassword);
        var res = await customer.DeleteAsync($"/api/v1/events/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, res.StatusCode);
    }

    [Fact]
    public async Task Swagger_has_no_delete_operations()
    {
        var doc = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var methods = doc.GetProperty("paths").EnumerateObject().SelectMany(p => p.Value.EnumerateObject().Select(m => m.Name));
        Assert.DoesNotContain("delete", methods);
    }
}

[Collection(ApiCollection.Name)]
public sealed class BookingAndReviewTests(ApiFactory factory)
{
    [Fact]
    public async Task Review_is_only_allowed_after_a_completed_booking_and_only_once()
    {
        var customer = await factory.ClientForAsync("customer@velora.lk", ApiFactory.DemoPassword);
        var vendor = await factory.ClientForAsync("vendor@velora.lk", ApiFactory.DemoPassword);
        var listings = await (await customer.GetAsync("/api/v1/listings")).DataAsync();
        var listing = listings.GetProperty("items")[0];
        var categoryId = (await (await customer.GetAsync("/api/v1/categories")).DataAsync())[0].GetProperty("id").GetGuid();

        var req = await customer.PostAsJsonAsync("/api/v1/bookings", new
        {
            vendorId = listing.GetProperty("vendorId").GetGuid(),
            listingId = listing.GetProperty("id").GetGuid(),
            categoryId,
            eventDate = "2027-08-01",
            location = "Galle",
            guests = 80,
        });
        Assert.Equal(HttpStatusCode.Created, req.StatusCode);
        var bookingId = (await req.DataAsync()).GetProperty("id").GetGuid();
        var review = new { bookingId, quality = 5, communication = 5, value = 4, professionalism = 5, title = "Lovely", body = "They were punctual and the photos were beautiful." };

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await customer.PostAsJsonAsync("/api/v1/reviews", review)).StatusCode);

        var validUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(HttpStatusCode.OK, (await vendor.PostAsJsonAsync($"/api/v1/bookings/{bookingId}/quote", new { amount = 120000, validUntil })).StatusCode);
        // The vendor sees the customer's contact details only once the quote is accepted
        var quoted = await (await vendor.GetAsync($"/api/v1/bookings/{bookingId}")).DataAsync();
        Assert.True(!quoted.TryGetProperty("customerContact", out var hidden) || hidden.ValueKind == System.Text.Json.JsonValueKind.Null);
        Assert.Equal(HttpStatusCode.OK, (await customer.PostAsync($"/api/v1/bookings/{bookingId}/accept", null)).StatusCode);
        var confirmed = await (await vendor.GetAsync($"/api/v1/bookings/{bookingId}")).DataAsync();
        Assert.Equal("customer@velora.lk", confirmed.GetProperty("customerContact").GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.OK, (await vendor.PostAsync($"/api/v1/bookings/{bookingId}/complete", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await customer.PostAsJsonAsync("/api/v1/reviews", review)).StatusCode);
        var again = await customer.PostAsJsonAsync("/api/v1/reviews", review);
        Assert.False(again.IsSuccessStatusCode);
    }
}

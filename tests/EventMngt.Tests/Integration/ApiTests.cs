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
        var account = await factory.RegisterAsync();
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email = account.Email, password = "wrong-password" });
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
        var first = (await factory.RegisterAsync()).Auth.GetProperty("refreshToken").GetString();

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
        var client = (await factory.RegisterAsync()).Client;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        var close = await client.PostAsJsonAsync("/api/v1/me/close-account", new { password = ApiFactory.TestPassword, confirm = "DELETE" });
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_use_admin_endpoints()
    {
        var client = (await factory.RegisterAsync()).Client;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/stats")).StatusCode);
    }
}

[Collection(ApiCollection.Name)]
public sealed class SoftDeleteTests(ApiFactory factory)
{
    [Fact]
    public async Task Post_delete_hides_the_row_and_admin_can_restore_it()
    {
        var customer = (await factory.RegisterAsync()).Client;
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
        Assert.Equal(HttpStatusCode.OK, (await customer.PostAsJsonAsync($"/api/v1/events/{id}/delete", new { reason = "test clean-up" })).StatusCode);
    }

    [Fact]
    public async Task Http_delete_is_not_supported()
    {
        var customer = (await factory.RegisterAsync()).Client;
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
    /// <summary>A random date within the 3-year booking window, so runs on the same database rarely meet on the demo vendor's calendar.</summary>
    internal static string FarDate() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30 + Random.Shared.Next(1000))).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task Review_is_only_allowed_after_a_completed_booking_and_only_once()
    {
        var account = await factory.RegisterAsync();
        var customer = account.Client;
        var vendor = await factory.ClientForAsync("vendor@velora.lk", ApiFactory.DemoPassword);
        // The demo vendor's own published listing, so the vendor below can quote it
        var listings = await (await vendor.GetAsync("/api/v1/listings/mine")).DataAsync();
        var listing = listings.GetProperty("items").EnumerateArray().First(l => l.GetProperty("status").GetString() == "published");
        var categoryId = (await (await customer.GetAsync("/api/v1/categories")).DataAsync())[0].GetProperty("id").GetGuid();

        var req = await customer.PostAsJsonAsync("/api/v1/bookings", new
        {
            vendorId = listing.GetProperty("vendorId").GetGuid(),
            listingId = listing.GetProperty("id").GetGuid(),
            categoryId,
            eventDate = FarDate(),
            location = "Galle",
            guests = 80,
        });
        Assert.Equal(HttpStatusCode.Created, req.StatusCode);
        var bookingId = (await req.DataAsync()).GetProperty("id").GetGuid();
        factory.CleanUpBooking(bookingId);
        var review = new { bookingId, quality = 5, communication = 5, value = 4, professionalism = 5, title = "Lovely", body = "They were punctual and the photos were beautiful." };

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await customer.PostAsJsonAsync("/api/v1/reviews", review)).StatusCode);

        var validUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(HttpStatusCode.OK, (await vendor.PostAsJsonAsync($"/api/v1/bookings/{bookingId}/quote", new { amount = 120000, validUntil })).StatusCode);
        // The vendor sees the customer's contact details only once the quote is accepted
        var quoted = await (await vendor.GetAsync($"/api/v1/bookings/{bookingId}")).DataAsync();
        Assert.True(!quoted.TryGetProperty("customerContact", out var hidden) || hidden.ValueKind == System.Text.Json.JsonValueKind.Null);
        Assert.Equal(HttpStatusCode.OK, (await customer.PostAsync($"/api/v1/bookings/{bookingId}/accept", null)).StatusCode);
        var confirmed = await (await vendor.GetAsync($"/api/v1/bookings/{bookingId}")).DataAsync();
        Assert.Equal(account.Email, confirmed.GetProperty("customerContact").GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.OK, (await vendor.PostAsync($"/api/v1/bookings/{bookingId}/complete", null)).StatusCode);

        var posted = await customer.PostAsJsonAsync("/api/v1/reviews", review);
        Assert.Equal(HttpStatusCode.Created, posted.StatusCode);
        factory.CleanUpReview((await posted.DataAsync()).GetProperty("id").GetGuid());
        var again = await customer.PostAsJsonAsync("/api/v1/reviews", review);
        Assert.False(again.IsSuccessStatusCode);
    }
}

/// <summary>Vendors book a date for a customer by name and contact number; the date is held only once the customer confirms.</summary>
[Collection(ApiCollection.Name)]
public sealed class VendorBookingTests(ApiFactory factory)
{
    private async Task<(HttpClient Client, string Name, string Phone)> NewCustomerAsync()
    {
        var digits = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        var account = await factory.RegisterAsync(name: $"Test Customer {Guid.NewGuid().ToString()[..6]}", phone: $"+94 7{digits[..1]} {digits[1..]}");
        return (account.Client, account.Name, account.Phone!);
    }

    [Fact]
    public async Task Vendor_booking_waits_for_the_customer_and_the_first_to_confirm_gets_the_date()
    {
        var vendor = await factory.ClientForAsync("vendor@velora.lk", ApiFactory.DemoPassword);
        var categoryId = (await (await vendor.GetAsync("/api/v1/categories")).DataAsync())[0].GetProperty("id").GetGuid();
        var date = BookingAndReviewTests.FarDate();
        var (a, aName, aPhone) = await NewCustomerAsync();
        var (b, bName, bPhone) = await NewCustomerAsync();
        var (_, cName, cPhone) = await NewCustomerAsync();
        object Body(string name, string phone) => new { customerName = name, customerPhone = phone, eventDate = date, categoryId, amount = 50000, location = "Kandy", guests = 120 };

        // Only the number is needed and it must belong to a customer; spaces and the +94/0 prefix don't matter
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await vendor.PostAsJsonAsync("/api/v1/bookings/by-vendor", new { customerPhone = "011 000 0000", eventDate = date })).StatusCode);
        var localA = "0" + new string(aPhone.Where(char.IsDigit).ToArray())[2..];
        var sentA = await vendor.PostAsJsonAsync("/api/v1/bookings/by-vendor", new { customerPhone = localA, eventDate = date });
        Assert.Equal(HttpStatusCode.Created, sentA.StatusCode);
        var bookingA = await sentA.DataAsync();
        factory.CleanUpBooking(bookingA.GetProperty("id").GetGuid());
        Assert.Equal("quoted", bookingA.GetProperty("status").GetString());
        Assert.Equal(aName, bookingA.GetProperty("customerName").GetString());

        // Not reserved yet, so a second customer can be offered the same date
        var sentB = await vendor.PostAsJsonAsync("/api/v1/bookings/by-vendor", Body(bName, bPhone));
        Assert.Equal(HttpStatusCode.Created, sentB.StatusCode);
        var bookingB = await sentB.DataAsync();
        factory.CleanUpBooking(bookingB.GetProperty("id").GetGuid());

        // The customer sees it and is told in their messages
        var mine = await (await a.GetAsync("/api/v1/bookings/mine")).DataAsync();
        Assert.Contains(mine.GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetGuid() == bookingA.GetProperty("id").GetGuid());
        var threads = await (await a.GetAsync("/api/v1/conversations")).DataAsync();
        Assert.True(threads.GetArrayLength() > 0);

        Assert.Equal(HttpStatusCode.OK, (await a.PostAsync($"/api/v1/bookings/{bookingA.GetProperty("id").GetGuid()}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await b.PostAsync($"/api/v1/bookings/{bookingB.GetProperty("id").GetGuid()}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await vendor.PostAsJsonAsync("/api/v1/bookings/by-vendor", Body(cName, cPhone))).StatusCode);

        // Free the demo vendor's date again: open bookings are cancelled, then soft-deleted when the run ends
        foreach (var id in new[] { bookingA.GetProperty("id").GetGuid(), bookingB.GetProperty("id").GetGuid() })
            Assert.Equal(HttpStatusCode.OK, (await vendor.PostAsJsonAsync($"/api/v1/bookings/{id}/cancel", new { reason = "Automated test clean-up" })).StatusCode);
    }
}

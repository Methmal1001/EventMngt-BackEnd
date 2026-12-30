using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ImageMagick;

namespace EventMngt.Tests.Integration;

/// <summary>Offline payment proofs: paid plans stay hidden until an admin approves the slip.</summary>
[Collection(ApiCollection.Name)]
public sealed class PaymentTests(ApiFactory factory)
{
    private static readonly byte[] Png = Image(MagickFormat.Png);

    /// <summary>A real (tiny) image, so it can be converted to PDF</summary>
    private static byte[] Image(MagickFormat format, uint width = 120, uint height = 80)
    {
        using var image = new MagickImage(MagickColors.SteelBlue, width, height);
        return image.ToByteArray(format);
    }
    private static readonly byte[] Pdf = "%PDF-1.4\n%test slip\n"u8.ToArray();

    /// <summary>Registers a vendor account and creates its business profile on the given plan.</summary>
    private async Task<(HttpClient Client, Guid VendorId, string Slug)> NewVendorAsync(string plan)
    {
        var client = factory.CreateClient();
        var email = $"pay{Guid.NewGuid():N}@example.com";
        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "Payment Tester", email, password = "Passw0rd!x", role = "vendor" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await reg.DataAsync()).GetProperty("accessToken").GetString());

        var services = await (await client.GetAsync("/api/v1/service-types")).DataAsync();
        var serviceTypeId = services[0].GetProperty("id").GetGuid();
        var name = $"Pay Test {Guid.NewGuid().ToString()[..8]}";
        var profile = await client.PostAsJsonAsync($"/api/v1/vendor/profile?plan={plan}&billingCycle=monthly", new
        {
            name, serviceTypeId, categoryIds = Array.Empty<Guid>(), district = "Colombo", yearsExperience = 3, responseHours = 12,
        });
        Assert.Equal(HttpStatusCode.Created, profile.StatusCode);
        var data = await profile.DataAsync();
        return (client, data.GetProperty("profile").GetProperty("summary").GetProperty("id").GetGuid(), data.GetProperty("profile").GetProperty("summary").GetProperty("slug").GetString()!);
    }

    private static MultipartFormDataContent ProofForm(byte[] bytes, string fileName, string contentType, Guid? invoiceId = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("BankTransfer"), "method" },
            { new StringContent(DateTime.UtcNow.ToString("yyyy-MM-dd")), "paidOn" },
            { new StringContent("TRX-778812"), "bankReference" },
            { new StringContent("Payment Tester"), "payerName" },
        };
        if (invoiceId is { } id) form.Add(new StringContent(id.ToString()), "invoiceId");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return form;
    }

    [Fact]
    public async Task Paid_signup_stays_hidden_until_the_proof_is_approved()
    {
        var (vendor, vendorId, slug) = await NewVendorAsync("pro");
        var admin = await factory.ClientForAsync("admin@velora.lk", ApiFactory.AdminPassword);
        var anon = factory.CreateClient();

        var mine = await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync();
        Assert.Equal("pending_payment", mine.GetProperty("status").GetString());
        Assert.Equal("free", mine.GetProperty("membership").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/api/v1/vendors/{slug}")).StatusCode);

        var invoices = await (await vendor.GetAsync("/api/v1/invoices/mine")).DataAsync();
        var invoice = invoices.GetProperty("items")[0];
        Assert.Equal("pro", invoice.GetProperty("plan").GetString());
        Assert.Equal(4900m, invoice.GetProperty("amount").GetDecimal());

        // A listing can be prepared but not sent for review yet
        var serviceTypeId = mine.GetProperty("profile").GetProperty("summary").GetProperty("serviceType").GetProperty("id").GetGuid();
        var categories = await (await anon.GetAsync("/api/v1/categories")).DataAsync();
        var listing = await vendor.PostAsJsonAsync("/api/v1/listings", new
        {
            title = "Waiting listing", serviceTypeId, categoryIds = new[] { categories[0].GetProperty("id").GetGuid() },
            packages = new[] { new { tier = "basic", name = "Essential", price = 25000 } },
        });
        Assert.Equal(HttpStatusCode.Created, listing.StatusCode);
        var listingId = (await listing.DataAsync()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await vendor.PostAsync($"/api/v1/listings/{listingId}/submit", null)).StatusCode);

        // Until the payment is approved the vendor is on Free, which holds one listing: a second is refused
        var second = await vendor.PostAsJsonAsync("/api/v1/listings", new
        {
            title = "One too many", serviceTypeId, categoryIds = new[] { categories[0].GetProperty("id").GetGuid() },
            packages = new[] { new { tier = "basic", name = "Essential", price = 25000 } },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);

        // The slip goes in; a second one for the same invoice is refused while the first waits
        var sent = await vendor.PostAsync("/api/v1/payments", ProofForm(Png, "slip.png", "image/png"));
        Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
        var submission = await sent.DataAsync();
        var paymentId = submission.GetProperty("id").GetGuid();
        Assert.Equal("pending", submission.GetProperty("status").GetString());
        Assert.Equal("registration", submission.GetProperty("purpose").GetString());
        Assert.True(submission.GetProperty("reviewDueUtc").GetDateTime() > DateTime.UtcNow.AddDays(1));
        Assert.Equal(HttpStatusCode.Conflict, (await vendor.PostAsync("/api/v1/payments", ProofForm(Pdf, "slip.pdf", "application/pdf"))).StatusCode);

        // Only the vendor and admins can open the file
        var customer = await factory.ClientForAsync("customer@velora.lk", ApiFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.NotFound, (await customer.GetAsync($"/api/v1/payments/{paymentId}/proof")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync($"/api/v1/payments/{paymentId}/proof")).StatusCode);
        var file = await admin.GetAsync($"/api/v1/payments/{paymentId}/proof");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        // Images are stored as PDF, named after the proof and invoice, in the slip folder; the URL is saved with the record
        Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString((await file.Content.ReadAsByteArrayAsync())[..5]));
        var stored = submission.GetProperty("proofStoredFileName").GetString()!;
        Assert.Matches(@"^PAY-\d{4}-\d{5}_INV-\d{4}-\d{5}\.pdf$", stored);
        Assert.StartsWith(submission.GetProperty("reference").GetString()!, stored);
        Assert.True(File.Exists(Path.Combine(ApiFactory.ProofFolder, stored)));
        Assert.EndsWith($"/api/v1/payments/{paymentId}/proof", submission.GetProperty("proofUrl").GetString());
        Assert.Equal("image/png", submission.GetProperty("proofOriginalContentType").GetString());

        // Admins can't skip the payment by switching the profile on
        var activate = await admin.PostAsJsonAsync($"/api/v1/admin/vendors/{vendorId}/status", new { status = "active" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, activate.StatusCode);

        var approved = await admin.PostAsJsonAsync($"/api/v1/payments/{paymentId}/approve", new { note = "Matched on bank statement" });
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var record = await approved.DataAsync();
        Assert.Equal("approved", record.GetProperty("submission").GetProperty("status").GetString());
        Assert.Equal("paid", record.GetProperty("invoice").GetProperty("status").GetString());
        Assert.Equal(64, record.GetProperty("proofSha256").GetString()!.Length);

        mine = await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync();
        Assert.Equal("active", mine.GetProperty("status").GetString());
        Assert.Equal("pro", mine.GetProperty("membership").GetString());
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync($"/api/v1/vendors/{slug}")).StatusCode);
        var myListings = await (await vendor.GetAsync("/api/v1/listings/mine")).DataAsync();
        var afterListing = myListings.GetProperty("items").EnumerateArray().Single(l => l.GetProperty("id").GetGuid() == listingId);
        Assert.Equal("pending_review", afterListing.GetProperty("status").GetString());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"/api/v1/payments/{paymentId}/approve", new { })).StatusCode);
    }

    [Fact]
    public async Task Rejected_proof_can_be_sent_again()
    {
        var (vendor, _, _) = await NewVendorAsync("premium");
        var admin = await factory.ClientForAsync("admin@velora.lk", ApiFactory.AdminPassword);

        var first = await (await vendor.PostAsync("/api/v1/payments", ProofForm(Pdf, "slip.pdf", "application/pdf"))).DataAsync();
        var firstId = first.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/v1/payments/{firstId}/reject", new { reason = "" })).StatusCode);
        var rejected = await admin.PostAsJsonAsync($"/api/v1/payments/{firstId}/reject", new { reason = "The amount on the slip is LKR 1,250, not LKR 12,500." });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);

        var mine = await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync();
        Assert.Equal("pending_payment", mine.GetProperty("status").GetString());
        var again = await vendor.PostAsync("/api/v1/payments", ProofForm(Png, "slip2.png", "image/png"));
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);

        var list = await (await vendor.GetAsync("/api/v1/payments/mine")).DataAsync();
        Assert.Equal(2, list.GetArrayLength());
    }

    [Fact]
    public async Task Proof_file_must_be_a_real_image_or_pdf()
    {
        var (vendor, _, _) = await NewVendorAsync("pro");
        var fake = await vendor.PostAsync("/api/v1/payments", ProofForm("not really a pdf"u8.ToArray(), "slip.pdf", "application/pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, fake.StatusCode);
        var exe = await vendor.PostAsync("/api/v1/payments", ProofForm([0x4D, 0x5A, 0x90, 0x00], "slip.exe", "application/octet-stream"));
        Assert.Equal(HttpStatusCode.BadRequest, exe.StatusCode);
        var none = await vendor.PostAsync("/api/v1/payments", new MultipartFormDataContent { { new StringContent("BankTransfer"), "method" } });
        Assert.Equal(HttpStatusCode.BadRequest, none.StatusCode);
    }

    [Fact]
    public async Task Proof_type_comes_from_the_file_content_not_its_name()
    {
        var (vendor, _, _) = await NewVendorAsync("pro");
        // A JPEG saved as .png (a large landscape photo, as phones take them)
        var res = await vendor.PostAsync("/api/v1/payments", ProofForm(Image(MagickFormat.Jpeg, 3000, 2000), "farm2.png", "image/png"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var data = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("image/jpeg", data.GetProperty("proofOriginalContentType").GetString());
        Assert.Equal("application/pdf", data.GetProperty("proofContentType").GetString());
        Assert.Equal("farm2.png", data.GetProperty("proofFileName").GetString());
        var path = Path.Combine(ApiFactory.ProofFolder, data.GetProperty("proofStoredFileName").GetString()!);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path)[..5]));
    }

    [Theory]
    [InlineData("gif")]
    [InlineData("webp")]
    [InlineData("bmp")]
    [InlineData("tiff")]
    public async Task Any_common_image_type_is_converted_to_pdf(string kind)
    {
        var (vendor, _, _) = await NewVendorAsync("pro");
        var format = kind switch { "gif" => MagickFormat.Gif, "webp" => MagickFormat.WebP, "bmp" => MagickFormat.Bmp, _ => MagickFormat.Tiff };
        var res = await vendor.PostAsync("/api/v1/payments", ProofForm(Image(format), $"slip.{kind}", "application/octet-stream"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var data = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("application/pdf", data.GetProperty("proofContentType").GetString());
        Assert.True(File.Exists(Path.Combine(ApiFactory.ProofFolder, data.GetProperty("proofStoredFileName").GetString()!)));
    }

    [Fact]
    public async Task Upgrade_keeps_the_current_plan_until_the_payment_is_approved()
    {
        var (vendor, _, _) = await NewVendorAsync("free");
        var admin = await factory.ClientForAsync("admin@velora.lk", ApiFactory.AdminPassword);
        var mine = await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync();
        Assert.Equal("active", mine.GetProperty("status").GetString());

        var change = await (await vendor.PostAsJsonAsync("/api/v1/vendor/profile/membership", new { plan = "premium", billingCycle = "yearly" })).DataAsync();
        Assert.True(change.GetProperty("paymentRequired").GetBoolean());
        Assert.Equal("free", change.GetProperty("plan").GetString());
        var invoiceId = change.GetProperty("invoice").GetProperty("id").GetGuid();
        Assert.Equal(125000m, change.GetProperty("invoice").GetProperty("amount").GetDecimal());

        var sent = await (await vendor.PostAsync("/api/v1/payments", ProofForm(Png, "slip.png", "image/png", invoiceId))).DataAsync();
        Assert.Equal("plan_change", sent.GetProperty("purpose").GetString());
        // Another plan change waits until this one is checked
        Assert.Equal(HttpStatusCode.Conflict, (await vendor.PostAsJsonAsync("/api/v1/vendor/profile/membership", new { plan = "pro", billingCycle = "monthly" })).StatusCode);
        Assert.Equal("free", (await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync()).GetProperty("membership").GetString());

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/v1/payments/{sent.GetProperty("id").GetGuid()}/approve", new { })).StatusCode);
        Assert.Equal("premium", (await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync()).GetProperty("membership").GetString());

        var queue = await (await admin.GetAsync("/api/v1/payments?status=approved&pageSize=100")).DataAsync();
        Assert.Contains(queue.GetProperty("items").EnumerateArray(), p => p.GetProperty("invoiceId").GetGuid() == invoiceId);
    }

    [Fact]
    public async Task Choosing_free_while_waiting_activates_the_profile_and_voids_the_invoice()
    {
        var (vendor, _, _) = await NewVendorAsync("pro");
        var res = await vendor.PostAsJsonAsync("/api/v1/vendor/profile/membership", new { plan = "free", billingCycle = "monthly" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var mine = await (await vendor.GetAsync("/api/v1/vendor/profile")).DataAsync();
        Assert.Equal("active", mine.GetProperty("status").GetString());
        var invoice = (await (await vendor.GetAsync("/api/v1/invoices/mine")).DataAsync()).GetProperty("items")[0];
        Assert.Equal("void", invoice.GetProperty("status").GetString());
    }
}

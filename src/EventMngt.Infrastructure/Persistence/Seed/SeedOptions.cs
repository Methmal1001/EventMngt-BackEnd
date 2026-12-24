namespace EventMngt.Infrastructure.Persistence.Seed;

public sealed class SeedOptions
{
    public const string Section = "Seed";

    /// <summary>Apply pending EF Core migrations when the API starts (handy in development; use a deployment step in production).</summary>
    public bool MigrateOnStartup { get; set; }
    /// <summary>Create the demo customer, vendor and sample listing (development only).</summary>
    public bool DemoData { get; set; }
    /// <summary>First admin account. Skipped when the password is empty.</summary>
    public string AdminEmail { get; set; } = "admin@velora.lk";
    public string AdminPassword { get; set; } = string.Empty;
    public string DemoPassword { get; set; } = string.Empty;
}

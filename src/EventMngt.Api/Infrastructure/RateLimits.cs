namespace EventMngt.Api;

/// <summary>Named rate-limit policies. A global per-IP limit also applies to every request.</summary>
public static class RateLimits
{
    public const string Auth = "auth";
    public const string Forms = "forms";
    public const string Uploads = "uploads";
}

namespace EventMngt.Application.Common.Models;

/// <summary>Public URLs used in emails (appsettings "App" section).</summary>
public sealed class AppUrlOptions
{
    public const string Section = "App";

    /// <summary>Base URL of the Nuxt website, e.g. http://localhost:3000</summary>
    public string FrontendUrl { get; set; } = "http://localhost:3000";

    public string Link(string pathAndQuery) => $"{FrontendUrl.TrimEnd('/')}{pathAndQuery}";
}

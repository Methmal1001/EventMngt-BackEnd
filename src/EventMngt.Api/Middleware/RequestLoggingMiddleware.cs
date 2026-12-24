using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using EventMngt.Api.Infrastructure;
using EventMngt.Domain.Entities.Logging;

namespace EventMngt.Api.Middleware;

/// <summary>Queues one ApiRequestLogs row per API call (no request or response bodies, no query values for auth routes).</summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, LogQueue queue)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }
        var watch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            watch.Stop();
            var sub = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            queue.Enqueue(new ApiRequestLog
            {
                CorrelationId = context.TraceIdentifier,
                Method = context.Request.Method,
                Path = Truncate(path, 500)!,
                QueryString = path.Contains("/auth/", StringComparison.OrdinalIgnoreCase) ? null : Truncate(context.Request.QueryString.Value, 2000),
                StatusCode = context.Response.StatusCode,
                DurationMs = watch.ElapsedMilliseconds,
                UserId = Guid.TryParse(sub, out var id) ? id : null,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Truncate(context.Request.Headers.UserAgent.ToString(), 512),
                CreatedAtUtc = DateTime.UtcNow,
            });
        }
    }

    private static string? Truncate(string? value, int max) => string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];
}

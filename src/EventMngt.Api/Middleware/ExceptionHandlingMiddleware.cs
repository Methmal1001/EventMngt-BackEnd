using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using EventMngt.Api.Infrastructure;
using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventMngt.Api.Middleware;

/// <summary>Turns exceptions into the standard error envelope. Unexpected errors are logged to ErrorLogs and never leak details outside Development.</summary>
public sealed class ExceptionHandlingMiddleware(RequestDelegate next, LogQueue queue, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env, IOptions<JsonOptions> json)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, message, errors) = Map(ex);
            if (status >= 500)
            {
                logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
                var sub = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                queue.Enqueue(new ErrorLog
                {
                    CorrelationId = context.TraceIdentifier,
                    Message = ex.Message,
                    ExceptionType = ex.GetType().FullName,
                    StackTrace = ex.ToString(),
                    Path = context.Request.Path.Value,
                    Method = context.Request.Method,
                    UserId = Guid.TryParse(sub, out var id) ? id : null,
                    IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    CreatedAtUtc = DateTime.UtcNow,
                });
                if (env.IsDevelopment()) message = $"{message} ({ex.GetType().Name}: {ex.Message})";
            }
            else
            {
                logger.LogInformation("Request failed with {Status}: {Message}", status, ex.Message);
            }

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse.Fail(message, errors, context.TraceIdentifier), json.Value.JsonSerializerOptions));
        }
    }

    private static (int Status, string Message, IDictionary<string, string[]>? Errors) Map(Exception ex) => ex switch
    {
        RequestValidationException v => (StatusCodes.Status400BadRequest, v.Message, v.Errors),
        BusinessRuleException b => (StatusCodes.Status422UnprocessableEntity, b.Message, null),
        NotFoundException n => (StatusCodes.Status404NotFound, n.Message, null),
        UnauthorizedException u => (StatusCodes.Status401Unauthorized, u.Message, null),
        ForbiddenException f => (StatusCodes.Status403Forbidden, f.Message, null),
        ConflictException c => (StatusCodes.Status409Conflict, c.Message, null),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Someone else changed this at the same time. Reload and try again.", null),
        DbUpdateException d when d.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true
            => (StatusCodes.Status409Conflict, "This already exists.", null),
        BadHttpRequestException bad => (bad.StatusCode, "The request could not be read.", null),
        OperationCanceledException => (499, "The request was cancelled.", null),
        _ => (StatusCodes.Status500InternalServerError, "Something went wrong on our side. Please try again.", null),
    };
}

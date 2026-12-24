using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Logging;

/// <summary>Who changed which row, with old and new values (passwords and tokens are never written here).</summary>
public class AuditLog : LogEntity
{
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public AuditAction Action { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? ChangedColumns { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
}

/// <summary>One row per API request (bodies are not stored).</summary>
public class ApiRequestLog : LogEntity
{
    public string CorrelationId { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? QueryString { get; set; }
    public int StatusCode { get; set; }
    public long DurationMs { get; set; }
    public Guid? UserId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

/// <summary>Unhandled exceptions, linked to the request by CorrelationId.</summary>
public class ErrorLog : LogEntity
{
    public string CorrelationId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ExceptionType { get; set; }
    public string? StackTrace { get; set; }
    public string? Path { get; set; }
    public string? Method { get; set; }
    public Guid? UserId { get; set; }
    public string? IpAddress { get; set; }
}

/// <summary>Every sign-in attempt, successful or not.</summary>
public class LoginHistory : LogEntity
{
    public Guid? UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

/// <summary>Application log written by Serilog (warnings and errors).</summary>
public class SystemLog : LogEntity
{
    public string? Message { get; set; }
    public string? MessageTemplate { get; set; }
    public string? Level { get; set; }
    public DateTime TimeStamp { get; set; }
    public string? Exception { get; set; }
    public string? Properties { get; set; }
}

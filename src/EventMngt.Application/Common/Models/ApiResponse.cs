namespace EventMngt.Application.Common.Models;

/// <summary>Envelope used by every endpoint so the frontend can handle responses the same way.</summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public T? Data { get; init; }
    public IDictionary<string, string[]>? Errors { get; init; }
    public string? TraceId { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new() { Success = true, Data = data, Message = message };
}

public static class ApiResponse
{
    public static ApiResponse<object> Fail(string message, IDictionary<string, string[]>? errors = null, string? traceId = null) =>
        new() { Success = false, Message = message, Errors = errors, TraceId = traceId };

    public static ApiResponse<object> Ok(string message) => new() { Success = true, Message = message };
}

namespace EventMngt.Application.Common.Exceptions;

public class NotFoundException(string entity, object key) : Exception($"{entity} '{key}' was not found.");
public class ForbiddenException(string message = "You do not have permission to do this.") : Exception(message);
public class ConflictException(string message) : Exception(message);
public class UnauthorizedException(string message) : Exception(message);

/// <summary>Input problems, keyed by field name.</summary>
public class RequestValidationException(IDictionary<string, string[]> errors) : Exception("One or more fields are invalid.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
    public static RequestValidationException For(string field, string message) => new(new Dictionary<string, string[]> { [field] = [message] });
}

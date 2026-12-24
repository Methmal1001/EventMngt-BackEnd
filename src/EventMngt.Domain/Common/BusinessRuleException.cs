namespace EventMngt.Domain.Common;

/// <summary>Raised when an action breaks a business rule (e.g. accepting an expired quote).</summary>
public class BusinessRuleException(string message) : Exception(message);

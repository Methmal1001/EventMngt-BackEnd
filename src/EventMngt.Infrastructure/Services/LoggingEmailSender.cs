using EventMngt.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace EventMngt.Infrastructure.Services;

/// <summary>
/// Development email sender: writes the message to the log instead of sending it.
/// Replace with an SMTP or email-provider implementation of IEmailSender for production.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("Email (not sent, development sender) to {To}: {Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}

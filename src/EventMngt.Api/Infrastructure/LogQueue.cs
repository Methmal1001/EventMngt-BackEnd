using System.Threading.Channels;
using EventMngt.Domain.Common;
using EventMngt.Infrastructure.Persistence;

namespace EventMngt.Api.Infrastructure;

/// <summary>Request and error log rows are queued in memory and written in batches, so logging never slows a request down.</summary>
public sealed class LogQueue
{
    private readonly Channel<LogEntity> _channel = Channel.CreateBounded<LogEntity>(new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(LogEntity entry) => _channel.Writer.TryWrite(entry);
    public ChannelReader<LogEntity> Reader => _channel.Reader;
}

public sealed class LogWriterService(LogQueue queue, IServiceScopeFactory scopes, ILogger<LogWriterService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<LogEntity>(200);
        while (await queue.Reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false) || batch.Count > 0)
        {
            while (batch.Count < 200 && queue.Reader.TryRead(out var item)) batch.Add(item);
            if (batch.Count == 0) continue;
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.AddRange(batch);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not write {Count} log rows", batch.Count);
            }
            batch.Clear();
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // Flush what is left before the app stops.
        var rest = new List<LogEntity>();
        while (queue.Reader.TryRead(out var item)) rest.Add(item);
        if (rest.Count > 0)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.AddRange(rest);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) { logger.LogWarning(ex, "Could not flush {Count} log rows on shutdown", rest.Count); }
        }
        await base.StopAsync(cancellationToken);
    }
}

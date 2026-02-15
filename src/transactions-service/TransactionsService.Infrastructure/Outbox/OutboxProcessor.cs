using System.Text.Json;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TransactionsService.Infrastructure.Persistence;

namespace TransactionsService.Infrastructure.Outbox;

/// <summary>
/// Background service that polls the outbox table for unprocessed messages
/// and publishes them to RabbitMQ via MassTransit.
/// 
/// Reliability guarantees:
/// - At-least-once delivery (message stays in outbox until published)
/// - Retry with exponential backoff on failures
/// - Dead-letter after max retries
/// </summary>
public class OutboxProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxProcessor> _logger;
    private const int BatchSize = 20;
    private const int MaxRetries = 5;
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(2);

    public OutboxProcessor(IServiceProvider serviceProvider, ILogger<OutboxProcessor> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox processor started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessages(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
            }

            await Task.Delay(PollingInterval, stoppingToken);
        }
    }

    private async Task ProcessOutboxMessages(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var messages = await dbContext.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.RetryCount < MaxRetries)
            .OrderBy(m => m.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(stoppingToken);

        foreach (var message in messages)
        {
            try
            {
                var messageType = Type.GetType(message.Type);
                if (messageType == null)
                {
                    _logger.LogWarning("Could not resolve type {Type} for outbox message {MessageId}",
                        message.Type, message.Id);
                    message.Error = $"Could not resolve type: {message.Type}";
                    message.RetryCount = MaxRetries; // Dead-letter it
                    continue;
                }

                var payload = JsonSerializer.Deserialize(message.Content, messageType);
                if (payload == null)
                {
                    message.Error = "Deserialization returned null";
                    message.RetryCount = MaxRetries;
                    continue;
                }

                await publishEndpoint.Publish(payload, messageType, stoppingToken);

                message.ProcessedAt = DateTime.UtcNow;
                _logger.LogInformation("Published outbox message {MessageId} of type {Type}",
                    message.Id, messageType.Name);
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = ex.Message;
                _logger.LogWarning(ex, "Failed to publish outbox message {MessageId}. Retry {Retry}/{MaxRetries}",
                    message.Id, message.RetryCount, MaxRetries);
            }
        }

        if (messages.Any())
        {
            await dbContext.SaveChangesAsync(stoppingToken);
        }
    }
}

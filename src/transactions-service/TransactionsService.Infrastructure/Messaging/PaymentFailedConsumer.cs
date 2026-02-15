using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel.IntegrationEvents;
using TransactionsService.Domain.Interfaces;
using TransactionsService.Infrastructure.Inbox;
using TransactionsService.Infrastructure.Persistence;

namespace TransactionsService.Infrastructure.Messaging;

/// <summary>
/// Consumes PaymentFailedIntegrationEvent from Payments service.
/// Marks the corresponding transaction as Failed.
/// Implements idempotent consumption via inbox pattern.
/// </summary>
public class PaymentFailedConsumer : IConsumer<PaymentFailedIntegrationEvent>
{
    private readonly AppDbContext _dbContext;
    private readonly ITransactionRepository _repository;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        AppDbContext dbContext,
        ITransactionRepository repository,
        ILogger<PaymentFailedConsumer> logger)
    {
        _dbContext = dbContext;
        _repository = repository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailedIntegrationEvent> context)
    {
        var messageId = context.MessageId ?? Guid.NewGuid();
        var consumerType = nameof(PaymentFailedConsumer);

        var alreadyProcessed = await _dbContext.InboxMessages
            .AnyAsync(i => i.MessageId == messageId && i.ConsumerType == consumerType);

        if (alreadyProcessed)
        {
            _logger.LogWarning("Message {MessageId} already processed by {Consumer}. Skipping.",
                messageId, consumerType);
            return;
        }

        var evt = context.Message;
        _logger.LogWarning(
            "Processing PaymentFailed for transaction {TransactionId}. Reason: {Reason}",
            evt.TransactionId, evt.Reason);

        var transaction = await _repository.GetByIdAsync(evt.TransactionId);
        if (transaction == null)
        {
            _logger.LogError("Transaction {TransactionId} not found for payment failure", evt.TransactionId);
            throw new InvalidOperationException($"Transaction {evt.TransactionId} not found");
        }

        transaction.MarkAsFailed();
        _repository.Update(transaction);

        await _dbContext.InboxMessages.AddAsync(new InboxMessage
        {
            MessageId = messageId,
            ConsumerType = consumerType,
            ProcessedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Transaction {TransactionId} marked as Failed", evt.TransactionId);
    }
}

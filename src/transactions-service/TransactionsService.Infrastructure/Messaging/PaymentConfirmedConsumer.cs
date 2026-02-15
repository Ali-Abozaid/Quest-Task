using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedKernel.IntegrationEvents;
using TransactionsService.Domain.Interfaces;
using TransactionsService.Infrastructure.Inbox;
using TransactionsService.Infrastructure.Persistence;

namespace TransactionsService.Infrastructure.Messaging;

/// <summary>
/// Consumes PaymentConfirmedIntegrationEvent from Payments service.
/// Marks the corresponding transaction as Completed.
/// 
/// Implements idempotency via inbox pattern:
/// checks if message was already processed before handling.
/// </summary>
public class PaymentConfirmedConsumer : IConsumer<PaymentConfirmedIntegrationEvent>
{
    private readonly AppDbContext _dbContext;
    private readonly ITransactionRepository _repository;
    private readonly ILogger<PaymentConfirmedConsumer> _logger;

    public PaymentConfirmedConsumer(
        AppDbContext dbContext,
        ITransactionRepository repository,
        ILogger<PaymentConfirmedConsumer> logger)
    {
        _dbContext = dbContext;
        _repository = repository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentConfirmedIntegrationEvent> context)
    {
        var messageId = context.MessageId ?? Guid.NewGuid();
        var consumerType = nameof(PaymentConfirmedConsumer);

        // Idempotency check
        var alreadyProcessed = await _dbContext.InboxMessages
            .AnyAsync(i => i.MessageId == messageId && i.ConsumerType == consumerType);

        if (alreadyProcessed)
        {
            _logger.LogWarning("Message {MessageId} already processed by {Consumer}. Skipping.",
                messageId, consumerType);
            return;
        }

        var evt = context.Message;
        _logger.LogInformation(
            "Processing PaymentConfirmed for transaction {TransactionId}. Payment: {PaymentId}, Amount: {Amount}",
            evt.TransactionId, evt.PaymentId, evt.Amount);

        var transaction = await _repository.GetByIdAsync(evt.TransactionId);
        if (transaction == null)
        {
            _logger.LogError("Transaction {TransactionId} not found for payment confirmation", evt.TransactionId);
            throw new InvalidOperationException($"Transaction {evt.TransactionId} not found");
        }

        transaction.MarkAsCompleted();
        _repository.Update(transaction);

        // Record in inbox for idempotency
        await _dbContext.InboxMessages.AddAsync(new InboxMessage
        {
            MessageId = messageId,
            ConsumerType = consumerType,
            ProcessedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Transaction {TransactionId} marked as Completed", evt.TransactionId);
    }
}

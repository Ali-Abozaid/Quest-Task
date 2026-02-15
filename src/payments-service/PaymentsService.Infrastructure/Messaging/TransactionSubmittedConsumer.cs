using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.Commands.StartPayment;
using PaymentsService.Infrastructure.Inbox;
using PaymentsService.Infrastructure.Persistence;
using SharedKernel.IntegrationEvents;

namespace PaymentsService.Infrastructure.Messaging;

/// <summary>
/// Consumes TransactionSubmittedIntegrationEvent from Transactions service.
/// Automatically creates a payment intent for the submitted transaction.
/// 
/// Implements idempotent consumption via inbox pattern.
/// </summary>
public class TransactionSubmittedConsumer : IConsumer<TransactionSubmittedIntegrationEvent>
{
    private readonly AppDbContext _dbContext;
    private readonly IMediator _mediator;
    private readonly ILogger<TransactionSubmittedConsumer> _logger;

    public TransactionSubmittedConsumer(
        AppDbContext dbContext,
        IMediator mediator,
        ILogger<TransactionSubmittedConsumer> logger)
    {
        _dbContext = dbContext;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<TransactionSubmittedIntegrationEvent> context)
    {
        var messageId = context.MessageId ?? Guid.NewGuid();
        var consumerType = nameof(TransactionSubmittedConsumer);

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
            "Processing TransactionSubmitted. TransactionId: {TransactionId}, Amount: {Amount} {Currency}",
            evt.TransactionId, evt.TotalAmount, evt.Currency);

        // Use the application command to create a payment
        var command = new StartPaymentCommand(evt.TransactionId, evt.TotalAmount, evt.Currency);
        var result = await _mediator.Send(command);

        // Record in inbox
        await _dbContext.InboxMessages.AddAsync(new InboxMessage
        {
            MessageId = messageId,
            ConsumerType = consumerType,
            ProcessedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Payment {PaymentId} created for transaction {TransactionId}",
            result.Id, evt.TransactionId);
    }
}

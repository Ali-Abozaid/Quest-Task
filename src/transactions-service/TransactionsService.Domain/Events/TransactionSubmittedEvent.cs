using TransactionsService.Domain.Common;

namespace TransactionsService.Domain.Events;

/// <summary>
/// Raised when a transaction is submitted for payment.
/// This triggers the cross-service workflow: Payments service
/// will create a payment intent upon receiving this event.
/// </summary>
public record TransactionSubmittedEvent(
    Guid TransactionId,
    decimal TotalAmount,
    string Currency
) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

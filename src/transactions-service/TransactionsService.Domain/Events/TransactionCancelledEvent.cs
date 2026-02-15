using TransactionsService.Domain.Common;

namespace TransactionsService.Domain.Events;

/// <summary>
/// Raised when a transaction is cancelled.
/// </summary>
public record TransactionCancelledEvent(
    Guid TransactionId
) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

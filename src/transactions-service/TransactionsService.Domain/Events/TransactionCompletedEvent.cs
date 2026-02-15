using TransactionsService.Domain.Common;

namespace TransactionsService.Domain.Events;

/// <summary>
/// Raised when a transaction is marked as completed (payment confirmed).
/// </summary>
public record TransactionCompletedEvent(
    Guid TransactionId
) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

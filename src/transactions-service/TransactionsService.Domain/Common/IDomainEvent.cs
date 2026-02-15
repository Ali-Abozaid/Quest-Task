namespace TransactionsService.Domain.Common;

/// <summary>
/// Marker interface for domain events.
/// Domain events represent something that happened in the domain
/// that other parts of the system may be interested in.
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}

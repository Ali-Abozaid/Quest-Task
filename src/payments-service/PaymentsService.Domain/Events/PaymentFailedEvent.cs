using PaymentsService.Domain.Common;

namespace PaymentsService.Domain.Events;

public record PaymentFailedEvent(
    Guid PaymentId,
    Guid TransactionId,
    string Reason
) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

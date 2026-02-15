using PaymentsService.Domain.Common;

namespace PaymentsService.Domain.Events;

public record PaymentConfirmedEvent(
    Guid PaymentId,
    Guid TransactionId,
    decimal Amount
) : IDomainEvent
{
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

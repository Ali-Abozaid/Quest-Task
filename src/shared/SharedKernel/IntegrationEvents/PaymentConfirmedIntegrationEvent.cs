namespace SharedKernel.IntegrationEvents;

/// <summary>
/// Published by Payments service when payment is confirmed.
/// Consumed by Transactions service to mark transaction as completed.
/// </summary>
public record PaymentConfirmedIntegrationEvent
{
    public Guid PaymentId { get; init; }
    public Guid TransactionId { get; init; }
    public decimal Amount { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid CorrelationId { get; init; }
}

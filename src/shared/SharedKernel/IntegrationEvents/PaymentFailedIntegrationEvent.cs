namespace SharedKernel.IntegrationEvents;

/// <summary>
/// Published by Payments service when payment fails.
/// Consumed by Transactions service to mark transaction as failed.
/// </summary>
public record PaymentFailedIntegrationEvent
{
    public Guid PaymentId { get; init; }
    public Guid TransactionId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; }
    public Guid CorrelationId { get; init; }
}

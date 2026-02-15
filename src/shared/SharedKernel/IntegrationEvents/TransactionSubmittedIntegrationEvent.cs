namespace SharedKernel.IntegrationEvents;

/// <summary>
/// Published by Transactions service when a transaction is submitted.
/// Consumed by Payments service to start payment processing.
/// </summary>
public record TransactionSubmittedIntegrationEvent
{
    public Guid TransactionId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "EGP";
    public DateTime OccurredAt { get; init; }
    public Guid CorrelationId { get; init; }
}

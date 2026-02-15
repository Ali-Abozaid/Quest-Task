namespace TransactionsService.Infrastructure.Outbox;

/// <summary>
/// Represents a message in the transactional outbox.
/// Messages are stored in the same DB transaction as domain changes,
/// then published to the message broker by a background processor.
/// This guarantees at-least-once delivery.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }
}

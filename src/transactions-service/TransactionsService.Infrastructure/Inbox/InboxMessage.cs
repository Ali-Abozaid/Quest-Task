namespace TransactionsService.Infrastructure.Inbox;

/// <summary>
/// Tracks processed incoming messages for idempotency.
/// Before processing an event, we check if its MessageId
/// already exists in the inbox. If so, we skip it.
/// </summary>
public class InboxMessage
{
    public Guid MessageId { get; set; }
    public string ConsumerType { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}

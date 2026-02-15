namespace PaymentsService.Infrastructure.Inbox;

public class InboxMessage
{
    public Guid MessageId { get; set; }
    public string ConsumerType { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}

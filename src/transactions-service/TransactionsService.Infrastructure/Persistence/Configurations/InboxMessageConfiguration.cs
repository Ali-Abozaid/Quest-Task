using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransactionsService.Infrastructure.Inbox;

namespace TransactionsService.Infrastructure.Persistence.Configurations;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");
        builder.HasKey(i => i.MessageId);

        builder.Property(i => i.ConsumerType).IsRequired().HasMaxLength(500);
        builder.Property(i => i.ProcessedAt).IsRequired();
    }
}

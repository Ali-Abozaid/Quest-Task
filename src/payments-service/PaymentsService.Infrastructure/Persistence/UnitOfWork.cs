using System.Text.Json;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Common;
using PaymentsService.Domain.Events;
using PaymentsService.Infrastructure.Outbox;
using SharedKernel.IntegrationEvents;

namespace PaymentsService.Infrastructure.Persistence;

/// <summary>
/// UnitOfWork for Payments service.
/// Converts domain events to outbox messages for reliable cross-service communication.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var aggregatesWithEvents = _context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = aggregatesWithEvents
            .SelectMany(a => a.DomainEvents)
            .ToList();

        foreach (var domainEvent in domainEvents)
        {
            var integrationEvent = MapToIntegrationEvent(domainEvent);
            if (integrationEvent == null) continue;

            var outboxMessage = new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = integrationEvent.GetType().AssemblyQualifiedName!,
                Content = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType()),
                CreatedAt = DateTime.UtcNow
            };

            await _context.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
        }

        foreach (var aggregate in aggregatesWithEvents)
        {
            aggregate.ClearDomainEvents();
        }

        return await _context.SaveChangesAsync(cancellationToken);
    }

    private static object? MapToIntegrationEvent(IDomainEvent domainEvent)
    {
        return domainEvent switch
        {
            PaymentConfirmedEvent e => new PaymentConfirmedIntegrationEvent
            {
                PaymentId = e.PaymentId,
                TransactionId = e.TransactionId,
                Amount = e.Amount,
                OccurredAt = e.OccurredAt,
                CorrelationId = Guid.NewGuid()
            },
            PaymentFailedEvent e => new PaymentFailedIntegrationEvent
            {
                PaymentId = e.PaymentId,
                TransactionId = e.TransactionId,
                Reason = e.Reason,
                OccurredAt = e.OccurredAt,
                CorrelationId = Guid.NewGuid()
            },
            _ => null
        };
    }
}

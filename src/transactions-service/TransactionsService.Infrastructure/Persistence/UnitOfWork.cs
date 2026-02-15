using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Common;
using TransactionsService.Domain.Events;
using TransactionsService.Infrastructure.Outbox;
using SharedKernel.IntegrationEvents;

namespace TransactionsService.Infrastructure.Persistence;

/// <summary>
/// UnitOfWork intercepts domain events before saving and converts them
/// to outbox messages in the same database transaction.
/// This implements the Transactional Outbox Pattern.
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
        // Collect domain events from all tracked aggregates
        var aggregatesWithEvents = _context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = aggregatesWithEvents
            .SelectMany(a => a.DomainEvents)
            .ToList();

        // Convert domain events to outbox messages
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

        // Clear domain events
        foreach (var aggregate in aggregatesWithEvents)
        {
            aggregate.ClearDomainEvents();
        }

        // Save everything in a single transaction
        return await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Maps domain events to integration events for cross-service communication.
    /// Only events that need to cross bounded context boundaries are mapped.
    /// </summary>
    private static object? MapToIntegrationEvent(IDomainEvent domainEvent)
    {
        return domainEvent switch
        {
            TransactionSubmittedEvent e => new TransactionSubmittedIntegrationEvent
            {
                TransactionId = e.TransactionId,
                TotalAmount = e.TotalAmount,
                Currency = e.Currency,
                OccurredAt = e.OccurredAt,
                CorrelationId = Guid.NewGuid()
            },
            // Other domain events stay internal (no integration event needed)
            _ => null
        };
    }
}

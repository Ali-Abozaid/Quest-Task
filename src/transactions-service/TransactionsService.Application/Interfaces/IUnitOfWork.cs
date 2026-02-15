namespace TransactionsService.Application.Interfaces;

/// <summary>
/// Unit of Work pattern - ensures all changes within a use case
/// are committed atomically (including outbox messages).
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

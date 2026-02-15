using TransactionsService.Domain.Entities;

namespace TransactionsService.Domain.Interfaces;

/// <summary>
/// Repository interface for the Transaction aggregate.
/// Defined in Domain layer to follow Dependency Inversion Principle.
/// Implementation lives in Infrastructure layer.
/// </summary>
public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
    void Update(Transaction transaction);
}

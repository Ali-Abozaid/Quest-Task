using TransactionsService.Domain.Common;
using TransactionsService.Domain.Exceptions;

namespace TransactionsService.Domain.Entities;

/// <summary>
/// Represents a line item within a Transaction.
/// A TransactionItem belongs to exactly one Transaction aggregate.
/// 
/// Invariants:
/// - Description must not be empty
/// - Amount must be positive
/// - Quantity must be at least 1
/// </summary>
public class TransactionItem : Entity
{
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int Quantity { get; private set; }
    public decimal TotalPrice => Amount * Quantity;

    // EF Core navigation
    public Guid TransactionId { get; private set; }

    private TransactionItem() { } // EF Core

    internal TransactionItem(Guid id, string description, decimal amount, int quantity, Guid transactionId)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new TransactionDomainException("Item description cannot be empty.");

        if (amount <= 0)
            throw new TransactionDomainException("Item amount must be positive.");

        if (quantity < 1)
            throw new TransactionDomainException("Item quantity must be at least 1.");

        Description = description;
        Amount = amount;
        Quantity = quantity;
        TransactionId = transactionId;
    }
}

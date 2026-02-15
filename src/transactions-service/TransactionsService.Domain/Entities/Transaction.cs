using TransactionsService.Domain.Common;
using TransactionsService.Domain.Enums;
using TransactionsService.Domain.Events;
using TransactionsService.Domain.Exceptions;

namespace TransactionsService.Domain.Entities;

/// <summary>
/// Transaction Aggregate Root.
/// 
/// Represents a financial transaction containing one or more items.
/// This is the primary aggregate in the Transactions bounded context.
/// 
/// Invariants:
/// - Items can only be added when status is Draft
/// - Transaction can only be submitted when Draft and has at least one item
/// - Transaction can only be cancelled when Draft or Submitted
/// - Transaction is marked Completed only upon payment confirmation
/// - Transaction is marked Failed only upon payment failure
/// - TotalAmount is always the sum of all item totals
/// </summary>
public class Transaction : AggregateRoot
{
    private readonly List<TransactionItem> _items = new();

    public string Reference { get; private set; } = string.Empty;
    public TransactionStatus Status { get; private set; }
    public decimal TotalAmount => _items.Sum(i => i.TotalPrice);
    public string Currency { get; private set; } = "EGP";
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public IReadOnlyList<TransactionItem> Items => _items.AsReadOnly();

    private Transaction() { } // EF Core

    /// <summary>
    /// Factory method: creates a new Transaction in Draft status.
    /// </summary>
    public static Transaction Create(string reference, string currency = "EGP")
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new TransactionDomainException("Transaction reference cannot be empty.");

        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            Currency = currency,
            Status = TransactionStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        return transaction;
    }

    /// <summary>
    /// Adds an item to the transaction.
    /// Only allowed when the transaction is in Draft status.
    /// </summary>
    public TransactionItem AddItem(string description, decimal amount, int quantity)
    {
        if (Status != TransactionStatus.Draft)
            throw new TransactionDomainException(
                $"Cannot add items to a transaction in '{Status}' status. Only Draft transactions accept new items.");

        var item = new TransactionItem(Guid.NewGuid(), description, amount, quantity, Id);
        _items.Add(item);
        UpdatedAt = DateTime.UtcNow;
        return item;
    }

    /// <summary>
    /// Submits the transaction for payment processing.
    /// Must be in Draft status and have at least one item.
    /// Raises TransactionSubmittedEvent.
    /// </summary>
    public void Submit()
    {
        if (Status != TransactionStatus.Draft)
            throw new TransactionDomainException(
                $"Cannot submit a transaction in '{Status}' status. Only Draft transactions can be submitted.");

        if (!_items.Any())
            throw new TransactionDomainException(
                "Cannot submit a transaction with no items. Add at least one item before submitting.");

        Status = TransactionStatus.Submitted;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new TransactionSubmittedEvent(Id, TotalAmount, Currency));
    }

    /// <summary>
    /// Cancels the transaction.
    /// Allowed when Draft or Submitted.
    /// Business rule: Completed or Failed transactions cannot be cancelled.
    /// </summary>
    public void Cancel()
    {
        if (Status == TransactionStatus.Completed)
            throw new TransactionDomainException(
                "Cannot cancel a completed transaction. The payment has already been confirmed.");

        if (Status == TransactionStatus.Failed)
            throw new TransactionDomainException(
                "Cannot cancel a failed transaction. It is already in a terminal state.");

        if (Status == TransactionStatus.Cancelled)
            throw new TransactionDomainException(
                "Transaction is already cancelled.");

        Status = TransactionStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new TransactionCancelledEvent(Id));
    }

    /// <summary>
    /// Marks the transaction as completed after payment confirmation.
    /// Can only transition from Submitted status.
    /// </summary>
    public void MarkAsCompleted()
    {
        if (Status != TransactionStatus.Submitted)
            throw new TransactionDomainException(
                $"Cannot complete a transaction in '{Status}' status. Only Submitted transactions can be completed.");

        Status = TransactionStatus.Completed;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new TransactionCompletedEvent(Id));
    }

    /// <summary>
    /// Marks the transaction as failed after payment failure.
    /// Can only transition from Submitted status.
    /// </summary>
    public void MarkAsFailed()
    {
        if (Status != TransactionStatus.Submitted)
            throw new TransactionDomainException(
                $"Cannot fail a transaction in '{Status}' status. Only Submitted transactions can be marked as failed.");

        Status = TransactionStatus.Failed;
        UpdatedAt = DateTime.UtcNow;
    }
}

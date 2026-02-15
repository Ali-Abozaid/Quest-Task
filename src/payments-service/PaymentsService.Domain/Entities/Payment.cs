using PaymentsService.Domain.Common;
using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Events;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Payment Aggregate Root.
/// 
/// Represents a payment intent for a specific transaction.
/// Each transaction has at most one payment.
/// 
/// Invariants:
/// - Amount must be positive
/// - Can only confirm or fail a Pending payment
/// - TransactionId links back to the originating transaction (cross-context reference by ID only)
/// </summary>
public class Payment : AggregateRoot
{
    public Guid TransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public PaymentStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? FailureReason { get; private set; }

    private Payment() { } // EF Core

    /// <summary>
    /// Factory method: creates a new Payment in Pending status.
    /// </summary>
    public static Payment StartPayment(Guid transactionId, decimal amount, string currency = "EGP")
    {
        if (amount <= 0)
            throw new PaymentDomainException("Payment amount must be positive.");

        return new Payment
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            Amount = amount,
            Currency = currency,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Confirms the payment. Raises PaymentConfirmedEvent.
    /// Only allowed when status is Pending.
    /// </summary>
    public void Confirm()
    {
        if (Status != PaymentStatus.Pending)
            throw new PaymentDomainException(
                $"Cannot confirm a payment in '{Status}' status. Only Pending payments can be confirmed.");

        Status = PaymentStatus.Confirmed;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new PaymentConfirmedEvent(Id, TransactionId, Amount));
    }

    /// <summary>
    /// Fails the payment with a reason. Raises PaymentFailedEvent.
    /// Only allowed when status is Pending.
    /// </summary>
    public void Fail(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new PaymentDomainException(
                $"Cannot fail a payment in '{Status}' status. Only Pending payments can be failed.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new PaymentDomainException("Failure reason must be provided.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new PaymentFailedEvent(Id, TransactionId, reason));
    }
}

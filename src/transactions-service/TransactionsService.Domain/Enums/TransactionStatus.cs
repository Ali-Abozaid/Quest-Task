namespace TransactionsService.Domain.Enums;

/// <summary>
/// Represents the lifecycle states of a Transaction.
/// 
/// State transitions:
///   Draft → Submitted → Completed
///   Draft → Cancelled
///   Submitted → Cancelled
///   Submitted → Failed (when payment fails)
/// </summary>
public enum TransactionStatus
{
    /// <summary>Initial state - items can be added/removed.</summary>
    Draft = 0,

    /// <summary>Transaction submitted for payment processing.</summary>
    Submitted = 1,

    /// <summary>Payment confirmed - transaction is complete.</summary>
    Completed = 2,

    /// <summary>Transaction was cancelled by the user.</summary>
    Cancelled = 3,

    /// <summary>Payment failed - transaction could not be completed.</summary>
    Failed = 4
}

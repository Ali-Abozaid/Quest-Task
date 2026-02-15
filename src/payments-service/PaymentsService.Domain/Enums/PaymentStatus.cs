namespace PaymentsService.Domain.Enums;

/// <summary>
/// Represents the lifecycle states of a Payment.
/// 
/// State transitions:
///   Pending → Confirmed
///   Pending → Failed
/// </summary>
public enum PaymentStatus
{
    /// <summary>Payment created, awaiting confirmation or failure.</summary>
    Pending = 0,

    /// <summary>Payment successfully confirmed.</summary>
    Confirmed = 1,

    /// <summary>Payment has failed.</summary>
    Failed = 2
}

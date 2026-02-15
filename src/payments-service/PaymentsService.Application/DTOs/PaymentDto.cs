namespace PaymentsService.Application.DTOs;

public record PaymentDto(
    Guid Id,
    Guid TransactionId,
    decimal Amount,
    string Currency,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? FailureReason
);

public record StartPaymentRequest(Guid TransactionId, decimal Amount, string Currency = "EGP");

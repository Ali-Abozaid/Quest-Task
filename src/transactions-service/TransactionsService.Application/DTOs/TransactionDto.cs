namespace TransactionsService.Application.DTOs;

public record TransactionDto(
    Guid Id,
    string Reference,
    string Status,
    decimal TotalAmount,
    string Currency,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<TransactionItemDto> Items
);

public record TransactionItemDto(
    Guid Id,
    string Description,
    decimal Amount,
    int Quantity,
    decimal TotalPrice
);

public record CreateTransactionRequest(string Reference, string Currency = "EGP");

public record AddTransactionItemRequest(string Description, decimal Amount, int Quantity);

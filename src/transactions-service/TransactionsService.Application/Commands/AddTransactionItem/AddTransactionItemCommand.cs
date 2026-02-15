using MediatR;
using TransactionsService.Application.DTOs;

namespace TransactionsService.Application.Commands.AddTransactionItem;

public record AddTransactionItemCommand(
    Guid TransactionId,
    string Description,
    decimal Amount,
    int Quantity
) : IRequest<TransactionDto>;

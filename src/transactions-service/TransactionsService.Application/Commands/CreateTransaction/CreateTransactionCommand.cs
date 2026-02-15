using MediatR;
using TransactionsService.Application.DTOs;

namespace TransactionsService.Application.Commands.CreateTransaction;

public record CreateTransactionCommand(string Reference, string Currency = "EGP")
    : IRequest<TransactionDto>;

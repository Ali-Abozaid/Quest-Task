using MediatR;
using TransactionsService.Application.DTOs;

namespace TransactionsService.Application.Commands.CancelTransaction;

public record CancelTransactionCommand(Guid TransactionId) : IRequest<TransactionDto>;

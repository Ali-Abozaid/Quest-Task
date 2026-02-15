using MediatR;
using TransactionsService.Application.DTOs;

namespace TransactionsService.Application.Commands.SubmitTransaction;

public record SubmitTransactionCommand(Guid TransactionId) : IRequest<TransactionDto>;

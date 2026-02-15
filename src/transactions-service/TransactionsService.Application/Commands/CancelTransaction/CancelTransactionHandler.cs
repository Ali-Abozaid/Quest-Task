using MediatR;
using Microsoft.Extensions.Logging;
using TransactionsService.Application.DTOs;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Exceptions;
using TransactionsService.Domain.Interfaces;

namespace TransactionsService.Application.Commands.CancelTransaction;

public class CancelTransactionHandler : IRequestHandler<CancelTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelTransactionHandler> _logger;

    public CancelTransactionHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CancelTransactionHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(CancelTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByIdAsync(request.TransactionId, cancellationToken)
            ?? throw new TransactionDomainException($"Transaction {request.TransactionId} not found.");

        _logger.LogInformation("Cancelling transaction {TransactionId}", request.TransactionId);

        transaction.Cancel();

        _repository.Update(transaction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transaction {TransactionId} cancelled", transaction.Id);

        return new TransactionDto(
            transaction.Id, transaction.Reference, transaction.Status.ToString(),
            transaction.TotalAmount, transaction.Currency, transaction.CreatedAt, transaction.UpdatedAt,
            transaction.Items.Select(i => new TransactionItemDto(i.Id, i.Description, i.Amount, i.Quantity, i.TotalPrice)).ToList()
        );
    }
}

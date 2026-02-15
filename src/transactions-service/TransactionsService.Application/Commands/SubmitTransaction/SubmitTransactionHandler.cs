using MediatR;
using Microsoft.Extensions.Logging;
using TransactionsService.Application.DTOs;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Exceptions;
using TransactionsService.Domain.Interfaces;

namespace TransactionsService.Application.Commands.SubmitTransaction;

public class SubmitTransactionHandler : IRequestHandler<SubmitTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SubmitTransactionHandler> _logger;

    public SubmitTransactionHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<SubmitTransactionHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(SubmitTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByIdAsync(request.TransactionId, cancellationToken)
            ?? throw new TransactionDomainException($"Transaction {request.TransactionId} not found.");

        _logger.LogInformation("Submitting transaction {TransactionId}", request.TransactionId);

        // Domain method enforces invariants and raises TransactionSubmittedEvent
        transaction.Submit();

        _repository.Update(transaction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transaction {TransactionId} submitted. Total: {Total} {Currency}",
            transaction.Id, transaction.TotalAmount, transaction.Currency);

        return new TransactionDto(
            transaction.Id, transaction.Reference, transaction.Status.ToString(),
            transaction.TotalAmount, transaction.Currency, transaction.CreatedAt, transaction.UpdatedAt,
            transaction.Items.Select(i => new TransactionItemDto(i.Id, i.Description, i.Amount, i.Quantity, i.TotalPrice)).ToList()
        );
    }
}

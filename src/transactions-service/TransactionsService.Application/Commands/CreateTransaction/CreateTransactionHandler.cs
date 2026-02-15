using MediatR;
using Microsoft.Extensions.Logging;
using TransactionsService.Application.DTOs;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Entities;
using TransactionsService.Domain.Interfaces;

namespace TransactionsService.Application.Commands.CreateTransaction;

public class CreateTransactionHandler : IRequestHandler<CreateTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateTransactionHandler> _logger;

    public CreateTransactionHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CreateTransactionHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(CreateTransactionCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating new transaction with reference {Reference}", request.Reference);

        var transaction = Transaction.Create(request.Reference, request.Currency);

        await _repository.AddAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transaction {TransactionId} created successfully", transaction.Id);

        return MapToDto(transaction);
    }

    private static TransactionDto MapToDto(Transaction t) => new(
        t.Id, t.Reference, t.Status.ToString(), t.TotalAmount, t.Currency,
        t.CreatedAt, t.UpdatedAt,
        t.Items.Select(i => new TransactionItemDto(i.Id, i.Description, i.Amount, i.Quantity, i.TotalPrice)).ToList()
    );
}

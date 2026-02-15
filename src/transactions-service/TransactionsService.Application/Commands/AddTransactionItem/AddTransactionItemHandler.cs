using MediatR;
using Microsoft.Extensions.Logging;
using TransactionsService.Application.DTOs;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Exceptions;
using TransactionsService.Domain.Interfaces;

namespace TransactionsService.Application.Commands.AddTransactionItem;

public class AddTransactionItemHandler : IRequestHandler<AddTransactionItemCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddTransactionItemHandler> _logger;

    public AddTransactionItemHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<AddTransactionItemHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(AddTransactionItemCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByIdAsync(request.TransactionId, cancellationToken)
            ?? throw new TransactionDomainException($"Transaction {request.TransactionId} not found.");

        _logger.LogInformation("Adding item to transaction {TransactionId}: {Description}",
            request.TransactionId, request.Description);

        transaction.AddItem(request.Description, request.Amount, request.Quantity);

        _repository.Update(transaction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item added to transaction {TransactionId}. New total: {Total}",
            transaction.Id, transaction.TotalAmount);

        return new TransactionDto(
            transaction.Id, transaction.Reference, transaction.Status.ToString(),
            transaction.TotalAmount, transaction.Currency, transaction.CreatedAt, transaction.UpdatedAt,
            transaction.Items.Select(i => new TransactionItemDto(i.Id, i.Description, i.Amount, i.Quantity, i.TotalPrice)).ToList()
        );
    }
}

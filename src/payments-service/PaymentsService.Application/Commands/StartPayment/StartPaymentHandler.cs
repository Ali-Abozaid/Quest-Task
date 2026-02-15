using MediatR;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Exceptions;
using PaymentsService.Domain.Interfaces;

namespace PaymentsService.Application.Commands.StartPayment;

public class StartPaymentHandler : IRequestHandler<StartPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<StartPaymentHandler> _logger;

    public StartPaymentHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<StartPaymentHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(StartPaymentCommand request, CancellationToken cancellationToken)
    {
        // Idempotency: check if payment already exists for this transaction
        var existing = await _repository.GetByTransactionIdAsync(request.TransactionId, cancellationToken);
        if (existing != null)
        {
            _logger.LogWarning("Payment already exists for transaction {TransactionId}. Returning existing payment {PaymentId}",
                request.TransactionId, existing.Id);
            return MapToDto(existing);
        }

        _logger.LogInformation("Starting payment for transaction {TransactionId}. Amount: {Amount} {Currency}",
            request.TransactionId, request.Amount, request.Currency);

        var payment = Payment.StartPayment(request.TransactionId, request.Amount, request.Currency);

        await _repository.AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} created for transaction {TransactionId}",
            payment.Id, payment.TransactionId);

        return MapToDto(payment);
    }

    private static PaymentDto MapToDto(Payment p) => new(
        p.Id, p.TransactionId, p.Amount, p.Currency, p.Status.ToString(),
        p.CreatedAt, p.UpdatedAt, p.FailureReason
    );
}

using MediatR;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Exceptions;
using PaymentsService.Domain.Interfaces;

namespace PaymentsService.Application.Commands.FailPayment;

public class FailPaymentHandler : IRequestHandler<FailPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FailPaymentHandler> _logger;

    public FailPaymentHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<FailPaymentHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(FailPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _repository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new PaymentDomainException($"Payment {request.PaymentId} not found.");

        _logger.LogInformation("Failing payment {PaymentId}. Reason: {Reason}",
            payment.Id, request.Reason);

        payment.Fail(request.Reason);

        _repository.Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogWarning("Payment {PaymentId} failed for transaction {TransactionId}. Reason: {Reason}",
            payment.Id, payment.TransactionId, request.Reason);

        return new PaymentDto(
            payment.Id, payment.TransactionId, payment.Amount, payment.Currency,
            payment.Status.ToString(), payment.CreatedAt, payment.UpdatedAt, payment.FailureReason
        );
    }
}

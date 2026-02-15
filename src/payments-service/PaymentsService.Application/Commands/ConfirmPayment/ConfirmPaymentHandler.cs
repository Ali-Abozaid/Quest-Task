using MediatR;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Exceptions;
using PaymentsService.Domain.Interfaces;

namespace PaymentsService.Application.Commands.ConfirmPayment;

public class ConfirmPaymentHandler : IRequestHandler<ConfirmPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ConfirmPaymentHandler> _logger;

    public ConfirmPaymentHandler(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<ConfirmPaymentHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PaymentDto> Handle(ConfirmPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _repository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new PaymentDomainException($"Payment {request.PaymentId} not found.");

        _logger.LogInformation("Confirming payment {PaymentId} for transaction {TransactionId}",
            payment.Id, payment.TransactionId);

        // Domain method enforces invariants and raises PaymentConfirmedEvent
        payment.Confirm();

        _repository.Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} confirmed. Amount: {Amount}",
            payment.Id, payment.Amount);

        return new PaymentDto(
            payment.Id, payment.TransactionId, payment.Amount, payment.Currency,
            payment.Status.ToString(), payment.CreatedAt, payment.UpdatedAt, payment.FailureReason
        );
    }
}

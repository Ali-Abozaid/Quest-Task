using MediatR;
using PaymentsService.Application.DTOs;

namespace PaymentsService.Application.Commands.StartPayment;

public record StartPaymentCommand(Guid TransactionId, decimal Amount, string Currency = "EGP")
    : IRequest<PaymentDto>;

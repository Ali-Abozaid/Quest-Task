using MediatR;
using PaymentsService.Application.DTOs;

namespace PaymentsService.Application.Commands.ConfirmPayment;

public record ConfirmPaymentCommand(Guid PaymentId) : IRequest<PaymentDto>;

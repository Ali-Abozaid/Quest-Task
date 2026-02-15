using MediatR;
using PaymentsService.Application.DTOs;

namespace PaymentsService.Application.Commands.FailPayment;

public record FailPaymentCommand(Guid PaymentId, string Reason) : IRequest<PaymentDto>;

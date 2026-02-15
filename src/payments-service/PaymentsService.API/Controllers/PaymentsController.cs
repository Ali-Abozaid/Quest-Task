using MediatR;
using Microsoft.AspNetCore.Mvc;
using PaymentsService.Application.Commands.ConfirmPayment;
using PaymentsService.Application.Commands.FailPayment;
using PaymentsService.Application.Commands.StartPayment;
using PaymentsService.Application.DTOs;

namespace PaymentsService.API.Controllers;

[ApiController]
[Route("[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IMediator mediator, ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Start a payment for a transaction.
    /// Also triggered automatically by TransactionSubmitted event.
    /// </summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> StartPayment([FromBody] StartPaymentRequest request)
    {
        _logger.LogInformation("POST /payments/start - TransactionId: {TransactionId}, Amount: {Amount}",
            request.TransactionId, request.Amount);

        var command = new StartPaymentCommand(request.TransactionId, request.Amount, request.Currency);
        var result = await _mediator.Send(command);

        return CreatedAtAction(nameof(StartPayment), new { id = result.Id }, result);
    }

    /// <summary>
    /// Confirm a pending payment.
    /// Publishes PaymentConfirmed event.
    /// </summary>
    [HttpPost("{id}/confirm")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmPayment(Guid id)
    {
        _logger.LogInformation("POST /payments/{PaymentId}/confirm", id);

        var command = new ConfirmPaymentCommand(id);
        var result = await _mediator.Send(command);

        return Ok(result);
    }

    /// <summary>
    /// Fail a pending payment with a reason.
    /// Publishes PaymentFailed event.
    /// </summary>
    [HttpPost("{id}/fail")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> FailPayment(Guid id, [FromBody] FailPaymentRequest request)
    {
        _logger.LogInformation("POST /payments/{PaymentId}/fail - Reason: {Reason}", id, request.Reason);

        var command = new FailPaymentCommand(id, request.Reason);
        var result = await _mediator.Send(command);

        return Ok(result);
    }
}

public record FailPaymentRequest(string Reason);

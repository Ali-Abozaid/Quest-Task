using MediatR;
using Microsoft.AspNetCore.Mvc;
using TransactionsService.Application.Commands.AddTransactionItem;
using TransactionsService.Application.Commands.CancelTransaction;
using TransactionsService.Application.Commands.CreateTransaction;
using TransactionsService.Application.Commands.SubmitTransaction;
using TransactionsService.Application.DTOs;

namespace TransactionsService.API.Controllers;

[ApiController]
[Route("[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(IMediator mediator, ILogger<TransactionsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Create a new transaction in Draft status.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionRequest request)
    {
        _logger.LogInformation("POST /transactions - Reference: {Reference}", request.Reference);

        var command = new CreateTransactionCommand(request.Reference, request.Currency);
        var result = await _mediator.Send(command);

        return CreatedAtAction(nameof(CreateTransaction), new { id = result.Id }, result);
    }

    /// <summary>
    /// Add an item to an existing Draft transaction.
    /// </summary>
    [HttpPost("{id}/items")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddItem(Guid id, [FromBody] AddTransactionItemRequest request)
    {
        _logger.LogInformation("POST /transactions/{TransactionId}/items - {Description}",
            id, request.Description);

        var command = new AddTransactionItemCommand(id, request.Description, request.Amount, request.Quantity);
        var result = await _mediator.Send(command);

        return Ok(result);
    }

    /// <summary>
    /// Submit a transaction for payment processing.
    /// Publishes TransactionSubmitted event.
    /// </summary>
    [HttpPost("{id}/submit")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid id)
    {
        _logger.LogInformation("POST /transactions/{TransactionId}/submit", id);

        var command = new SubmitTransactionCommand(id);
        var result = await _mediator.Send(command);

        return Ok(result);
    }

    /// <summary>
    /// Cancel a transaction (allowed when Draft or Submitted).
    /// </summary>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        _logger.LogInformation("POST /transactions/{TransactionId}/cancel", id);

        var command = new CancelTransactionCommand(id);
        var result = await _mediator.Send(command);

        return Ok(result);
    }
}

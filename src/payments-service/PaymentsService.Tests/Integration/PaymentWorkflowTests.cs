using FluentAssertions;
using MediatR;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.Commands.ConfirmPayment;
using PaymentsService.Application.Commands.FailPayment;
using PaymentsService.Application.Commands.StartPayment;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Interfaces;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Infrastructure.Persistence.Repositories;

namespace PaymentsService.Tests.Integration;

/// <summary>
/// Integration tests for the Payments service workflow.
/// Covers: start payment → confirm, and start payment → fail paths.
/// </summary>
public class PaymentWorkflowTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly AppDbContext _dbContext;

    public PaymentWorkflowTests()
    {
        var services = new ServiceCollection();

        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}"));

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddLogging();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<StartPaymentCommand>());

        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<AppDbContext>();
    }

    [Fact]
    public async Task HappyPath_StartAndConfirmPayment_ShouldProduceOutboxMessage()
    {
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var transactionId = Guid.NewGuid();

        // Step 1: Start payment
        var startResult = await mediator.Send(new StartPaymentCommand(transactionId, 500m, "EGP"));
        startResult.Id.Should().NotBeEmpty();
        startResult.Status.Should().Be("Pending");
        startResult.TransactionId.Should().Be(transactionId);

        // Step 2: Confirm payment
        var confirmResult = await mediator.Send(new ConfirmPaymentCommand(startResult.Id));
        confirmResult.Status.Should().Be("Confirmed");

        // Verify outbox
        var outboxMessages = await _dbContext.OutboxMessages.ToListAsync();
        outboxMessages.Should().HaveCount(1);
        outboxMessages.First().Type.Should().Contain("PaymentConfirmedIntegrationEvent");
    }

    [Fact]
    public async Task FailPath_StartAndFailPayment_ShouldProduceOutboxMessage()
    {
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var transactionId = Guid.NewGuid();

        var startResult = await mediator.Send(new StartPaymentCommand(transactionId, 500m));
        var failResult = await mediator.Send(new FailPaymentCommand(startResult.Id, "Insufficient funds"));

        failResult.Status.Should().Be("Failed");
        failResult.FailureReason.Should().Be("Insufficient funds");

        var outboxMessages = await _dbContext.OutboxMessages.ToListAsync();
        outboxMessages.Should().HaveCount(1);
        outboxMessages.First().Type.Should().Contain("PaymentFailedIntegrationEvent");
    }

    [Fact]
    public async Task StartPayment_Idempotent_ShouldReturnExistingPayment()
    {
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var transactionId = Guid.NewGuid();

        var first = await mediator.Send(new StartPaymentCommand(transactionId, 500m));
        var second = await mediator.Send(new StartPaymentCommand(transactionId, 500m));

        second.Id.Should().Be(first.Id); // Same payment returned
        var payments = await _dbContext.Payments.Where(p => p.TransactionId == transactionId).ToListAsync();
        payments.Should().HaveCount(1); // Only one created
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _serviceProvider.Dispose();
    }
}

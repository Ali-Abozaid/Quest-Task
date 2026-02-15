using FluentAssertions;
using MediatR;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TransactionsService.Application.Commands.AddTransactionItem;
using TransactionsService.Application.Commands.CancelTransaction;
using TransactionsService.Application.Commands.CreateTransaction;
using TransactionsService.Application.Commands.SubmitTransaction;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Enums;
using TransactionsService.Domain.Interfaces;
using TransactionsService.Infrastructure.Persistence;
using TransactionsService.Infrastructure.Persistence.Repositories;

namespace TransactionsService.Tests.Integration;

/// <summary>
/// Integration tests that exercise the full happy path:
/// Create → Add Items → Submit → verify outbox messages.
/// Uses in-memory database for isolated testing.
/// </summary>
public class TransactionWorkflowTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly AppDbContext _dbContext;

    public TransactionWorkflowTests()
    {
        var services = new ServiceCollection();

        // In-memory DB for testing
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}"));

        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddLogging();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<CreateTransactionCommand>());

        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<AppDbContext>();
    }

    [Fact]
    public async Task FullHappyPath_CreateAddItemsSubmit_ShouldProduceOutboxMessage()
    {
        // Arrange
        var mediator = _serviceProvider.GetRequiredService<IMediator>();

        // Step 1: Create transaction
        var createResult = await mediator.Send(new CreateTransactionCommand("TXN-INT-001", "EGP"));
        createResult.Id.Should().NotBeEmpty();
        createResult.Status.Should().Be("Draft");

        // Step 2: Add items
        var addResult1 = await mediator.Send(new AddTransactionItemCommand(
            createResult.Id, "Subscription Fee", 150m, 1));
        addResult1.Items.Should().HaveCount(1);
        addResult1.TotalAmount.Should().Be(150m);

        var addResult2 = await mediator.Send(new AddTransactionItemCommand(
            createResult.Id, "Processing Fee", 25m, 2));
        addResult2.Items.Should().HaveCount(2);
        addResult2.TotalAmount.Should().Be(200m);

        // Step 3: Submit transaction
        var submitResult = await mediator.Send(new SubmitTransactionCommand(createResult.Id));
        submitResult.Status.Should().Be("Submitted");

        // Verify: outbox message was created in same transaction
        var outboxMessages = await _dbContext.OutboxMessages.ToListAsync();
        outboxMessages.Should().HaveCount(1);
        outboxMessages.First().Type.Should().Contain("TransactionSubmittedIntegrationEvent");
        outboxMessages.First().ProcessedAt.Should().BeNull(); // Not yet published
    }

    [Fact]
    public async Task CancelFlow_ShouldTransitionCorrectly()
    {
        var mediator = _serviceProvider.GetRequiredService<IMediator>();

        var createResult = await mediator.Send(new CreateTransactionCommand("TXN-CANCEL-001"));
        createResult.Status.Should().Be("Draft");

        var cancelResult = await mediator.Send(new CancelTransactionCommand(createResult.Id));
        cancelResult.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task Submit_ThenCancel_ShouldWork()
    {
        var mediator = _serviceProvider.GetRequiredService<IMediator>();

        var createResult = await mediator.Send(new CreateTransactionCommand("TXN-SUBCANCEL-001"));
        await mediator.Send(new AddTransactionItemCommand(createResult.Id, "Item", 100m, 1));
        var submitResult = await mediator.Send(new SubmitTransactionCommand(createResult.Id));
        submitResult.Status.Should().Be("Submitted");

        var cancelResult = await mediator.Send(new CancelTransactionCommand(createResult.Id));
        cancelResult.Status.Should().Be("Cancelled");
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _serviceProvider.Dispose();
    }
}

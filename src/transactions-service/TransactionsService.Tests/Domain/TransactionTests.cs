using FluentAssertions;
using Xunit;
using TransactionsService.Domain.Entities;
using TransactionsService.Domain.Enums;
using TransactionsService.Domain.Events;
using TransactionsService.Domain.Exceptions;

namespace TransactionsService.Tests.Domain;

/// <summary>
/// Tests for Transaction aggregate invariants and business rules.
/// </summary>
public class TransactionTests
{
    [Fact]
    public void Create_WithValidReference_ShouldCreateDraftTransaction()
    {
        // Act
        var transaction = Transaction.Create("TXN-001");

        // Assert
        transaction.Id.Should().NotBeEmpty();
        transaction.Reference.Should().Be("TXN-001");
        transaction.Status.Should().Be(TransactionStatus.Draft);
        transaction.TotalAmount.Should().Be(0);
        transaction.Currency.Should().Be("EGP");
        transaction.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyReference_ShouldThrow(string? reference)
    {
        // Act & Assert
        var act = () => Transaction.Create(reference!);
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*reference*");
    }

    [Fact]
    public void AddItem_ToDraftTransaction_ShouldSucceed()
    {
        // Arrange
        var transaction = Transaction.Create("TXN-001");

        // Act
        var item = transaction.AddItem("Monthly subscription", 100m, 2);

        // Assert
        transaction.Items.Should().HaveCount(1);
        item.Description.Should().Be("Monthly subscription");
        item.Amount.Should().Be(100m);
        item.Quantity.Should().Be(2);
        item.TotalPrice.Should().Be(200m);
        transaction.TotalAmount.Should().Be(200m);
    }

    [Fact]
    public void AddItem_MultipleItems_ShouldCalculateTotalCorrectly()
    {
        // Arrange
        var transaction = Transaction.Create("TXN-001");

        // Act
        transaction.AddItem("Item A", 50m, 3);   // 150
        transaction.AddItem("Item B", 200m, 1);  // 200

        // Assert
        transaction.Items.Should().HaveCount(2);
        transaction.TotalAmount.Should().Be(350m);
    }

    [Fact]
    public void AddItem_WithNegativeAmount_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");

        var act = () => transaction.AddItem("Bad item", -10m, 1);
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*amount*positive*");
    }

    [Fact]
    public void AddItem_WithZeroQuantity_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");

        var act = () => transaction.AddItem("Bad item", 10m, 0);
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*quantity*");
    }

    [Fact]
    public void AddItem_ToSubmittedTransaction_ShouldThrow()
    {
        // Arrange
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();

        // Act & Assert
        var act = () => transaction.AddItem("New item", 50m, 1);
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*Cannot add items*");
    }

    [Fact]
    public void Submit_DraftWithItems_ShouldTransitionToSubmitted()
    {
        // Arrange
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);

        // Act
        transaction.Submit();

        // Assert
        transaction.Status.Should().Be(TransactionStatus.Submitted);
    }

    [Fact]
    public void Submit_ShouldRaiseTransactionSubmittedEvent()
    {
        // Arrange
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 2);

        // Act
        transaction.Submit();

        // Assert
        transaction.DomainEvents.Should().HaveCount(1);
        var domainEvent = transaction.DomainEvents.First().Should().BeOfType<TransactionSubmittedEvent>().Subject;
        domainEvent.TransactionId.Should().Be(transaction.Id);
        domainEvent.TotalAmount.Should().Be(200m);
    }

    [Fact]
    public void Submit_WithNoItems_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");

        var act = () => transaction.Submit();
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*no items*");
    }

    [Fact]
    public void Submit_AlreadySubmitted_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();

        var act = () => transaction.Submit();
        act.Should().Throw<TransactionDomainException>();
    }

    [Fact]
    public void Cancel_DraftTransaction_ShouldSucceed()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);

        transaction.Cancel();

        transaction.Status.Should().Be(TransactionStatus.Cancelled);
    }

    [Fact]
    public void Cancel_SubmittedTransaction_ShouldSucceed()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();
        transaction.ClearDomainEvents();

        transaction.Cancel();

        transaction.Status.Should().Be(TransactionStatus.Cancelled);
        transaction.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TransactionCancelledEvent>();
    }

    [Fact]
    public void Cancel_CompletedTransaction_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();
        transaction.MarkAsCompleted();

        var act = () => transaction.Cancel();
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*completed*");
    }

    [Fact]
    public void Cancel_AlreadyCancelled_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.Cancel();

        var act = () => transaction.Cancel();
        act.Should().Throw<TransactionDomainException>()
            .WithMessage("*already cancelled*");
    }

    [Fact]
    public void MarkAsCompleted_SubmittedTransaction_ShouldSucceed()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();
        transaction.ClearDomainEvents();

        transaction.MarkAsCompleted();

        transaction.Status.Should().Be(TransactionStatus.Completed);
        transaction.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TransactionCompletedEvent>();
    }

    [Fact]
    public void MarkAsCompleted_DraftTransaction_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");

        var act = () => transaction.MarkAsCompleted();
        act.Should().Throw<TransactionDomainException>();
    }

    [Fact]
    public void MarkAsFailed_SubmittedTransaction_ShouldSucceed()
    {
        var transaction = Transaction.Create("TXN-001");
        transaction.AddItem("Item", 100m, 1);
        transaction.Submit();

        transaction.MarkAsFailed();

        transaction.Status.Should().Be(TransactionStatus.Failed);
    }

    [Fact]
    public void MarkAsFailed_DraftTransaction_ShouldThrow()
    {
        var transaction = Transaction.Create("TXN-001");

        var act = () => transaction.MarkAsFailed();
        act.Should().Throw<TransactionDomainException>();
    }
}

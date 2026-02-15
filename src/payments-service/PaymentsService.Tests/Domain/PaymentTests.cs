using FluentAssertions;
using Xunit;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Events;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Tests.Domain;

/// <summary>
/// Tests for Payment aggregate invariants and business rules.
/// </summary>
public class PaymentTests
{
    [Fact]
    public void StartPayment_WithValidData_ShouldCreatePendingPayment()
    {
        // Act
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m, "EGP");

        // Assert
        payment.Id.Should().NotBeEmpty();
        payment.Amount.Should().Be(500m);
        payment.Currency.Should().Be("EGP");
        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.FailureReason.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void StartPayment_WithInvalidAmount_ShouldThrow(decimal amount)
    {
        var act = () => Payment.StartPayment(Guid.NewGuid(), amount);
        act.Should().Throw<PaymentDomainException>()
            .WithMessage("*amount*positive*");
    }

    [Fact]
    public void Confirm_PendingPayment_ShouldTransitionToConfirmed()
    {
        var transactionId = Guid.NewGuid();
        var payment = Payment.StartPayment(transactionId, 500m);

        payment.Confirm();

        payment.Status.Should().Be(PaymentStatus.Confirmed);
    }

    [Fact]
    public void Confirm_ShouldRaisePaymentConfirmedEvent()
    {
        var transactionId = Guid.NewGuid();
        var payment = Payment.StartPayment(transactionId, 500m);

        payment.Confirm();

        payment.DomainEvents.Should().HaveCount(1);
        var evt = payment.DomainEvents.First().Should().BeOfType<PaymentConfirmedEvent>().Subject;
        evt.PaymentId.Should().Be(payment.Id);
        evt.TransactionId.Should().Be(transactionId);
        evt.Amount.Should().Be(500m);
    }

    [Fact]
    public void Confirm_AlreadyConfirmed_ShouldThrow()
    {
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m);
        payment.Confirm();

        var act = () => payment.Confirm();
        act.Should().Throw<PaymentDomainException>()
            .WithMessage("*Cannot confirm*");
    }

    [Fact]
    public void Fail_PendingPayment_ShouldTransitionToFailed()
    {
        var transactionId = Guid.NewGuid();
        var payment = Payment.StartPayment(transactionId, 500m);

        payment.Fail("Insufficient funds");

        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be("Insufficient funds");
    }

    [Fact]
    public void Fail_ShouldRaisePaymentFailedEvent()
    {
        var transactionId = Guid.NewGuid();
        var payment = Payment.StartPayment(transactionId, 500m);

        payment.Fail("Card declined");

        payment.DomainEvents.Should().HaveCount(1);
        var evt = payment.DomainEvents.First().Should().BeOfType<PaymentFailedEvent>().Subject;
        evt.PaymentId.Should().Be(payment.Id);
        evt.TransactionId.Should().Be(transactionId);
        evt.Reason.Should().Be("Card declined");
    }

    [Fact]
    public void Fail_AlreadyFailed_ShouldThrow()
    {
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m);
        payment.Fail("Error");

        var act = () => payment.Fail("Another error");
        act.Should().Throw<PaymentDomainException>();
    }

    [Fact]
    public void Fail_WithEmptyReason_ShouldThrow()
    {
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m);

        var act = () => payment.Fail("");
        act.Should().Throw<PaymentDomainException>()
            .WithMessage("*reason*");
    }

    [Fact]
    public void Fail_ConfirmedPayment_ShouldThrow()
    {
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m);
        payment.Confirm();

        var act = () => payment.Fail("Too late");
        act.Should().Throw<PaymentDomainException>();
    }

    [Fact]
    public void Confirm_FailedPayment_ShouldThrow()
    {
        var payment = Payment.StartPayment(Guid.NewGuid(), 500m);
        payment.Fail("Error");

        var act = () => payment.Confirm();
        act.Should().Throw<PaymentDomainException>();
    }
}

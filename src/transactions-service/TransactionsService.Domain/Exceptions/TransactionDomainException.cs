namespace TransactionsService.Domain.Exceptions;

/// <summary>
/// Exception thrown when a domain invariant is violated in the Transactions context.
/// </summary>
public class TransactionDomainException : Exception
{
    public TransactionDomainException(string message) : base(message) { }

    public TransactionDomainException(string message, Exception innerException)
        : base(message, innerException) { }
}

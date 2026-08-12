using ConsoleAppTest.Models;

namespace ConsoleAppTest.Exceptions;

public class InvalidTransferException : Exception
{
    public InvalidTransferException(string message) : base(message) { }
}

public class AccountNotFoundException : Exception
{
    public Guid AccountId { get; }

    public AccountNotFoundException(Guid accountId) : base($"Account '{accountId}' was not found.")
    {
        AccountId = accountId;
    }
}

public class InsufficientFundsException : Exception
{
    public Guid AccountId { get; }
    public Money Requested { get; }
    public Money Available { get; }

    public InsufficientFundsException(Guid accountId, Money requested, Money available)
        : base($"Account '{accountId}' has insufficient funds: requested {requested}, available {available}.")
    {
        AccountId = accountId;
        Requested = requested;
        Available = available;
    }
}

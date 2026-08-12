using ConsoleAppTest.Exceptions;
using ConsoleAppTest.Interfaces;
using ConsoleAppTest.Models;

namespace ConsoleAppTest.Services;

public sealed class TransferService : ITransferService
{
    private readonly IAccountRepository _repository;

    public TransferService(IAccountRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public TransferResult Transfer(Guid fromAccountId, Guid toAccountId, Money amount)
    {
        if (fromAccountId == toAccountId)
            return TransferResult.Fail("Cannot transfer to the same account.");
        if (amount.Amount <= 0)
            return TransferResult.Fail("Transfer amount must be positive.");

        try
        {
            var from = _repository.GetById(fromAccountId);
            var to = _repository.GetById(toAccountId);

            // Each Debit/Credit call is independently thread-safe via CAS on Account's internal state.
            from.Debit(amount);
            to.Credit(amount);

            return TransferResult.Ok();
        }
        catch (Exception ex) when (ex is AccountNotFoundException or InsufficientFundsException or InvalidTransferException)
        {
            return TransferResult.Fail(ex.Message);
        }
    }
}

using ConsoleAppTest.Exceptions;

namespace ConsoleAppTest.Models;

/// <summary>Balance can only change via Debit/Credit so invariants (currency, non-negative) always hold.</summary>
public sealed class Account
{
    // Balance + version are swapped together via CAS so concurrent Debit/Credit calls never lose an update.
    private sealed record BalanceState(Money Balance, int Version);

    public Guid Id { get; }
    public string Owner { get; }
    public string Currency { get; }
    public Money Balance => Volatile.Read(ref _state).Balance;

    private BalanceState _state;

    public Account(Guid id, string owner, Money initialBalance)
    {
        if (string.IsNullOrWhiteSpace(owner))
            throw new ArgumentException("Owner is required.", nameof(owner));

        Id = id;
        Owner = owner;
        Currency = initialBalance.Currency;
        _state = new BalanceState(initialBalance, 0);
    }

    public void Debit(Money amount)
    {
        EnsureSameCurrency(amount);
        EnsurePositive(amount);

        ApplyChange(balance =>
        {
            if (balance.Amount < amount.Amount)
                throw new InsufficientFundsException(Id, amount, balance);
            return balance - amount;
        });
    }

    public void Credit(Money amount)
    {
        EnsureSameCurrency(amount);
        EnsurePositive(amount);

        ApplyChange(balance => balance + amount);
    }

    private void ApplyChange(Func<Money, Money> compute)
    {
        while (true)
        {
            var current = Volatile.Read(ref _state);
            var updated = current with { Balance = compute(current.Balance), Version = current.Version + 1 };

            if (Interlocked.CompareExchange(ref _state, updated, current) == current)
                return;
            // lost the race to another concurrent Debit/Credit — retry with the latest state
        }
    }

    private void EnsurePositive(Money amount)
    {
        if (amount.Amount <= 0)
            throw new InvalidTransferException("Transfer amount must be positive.");
    }

    private void EnsureSameCurrency(Money amount)
    {
        if (amount.Currency != Currency)
            throw new InvalidTransferException($"Currency mismatch: account is {Currency}, amount is {amount.Currency}.");
    }
}

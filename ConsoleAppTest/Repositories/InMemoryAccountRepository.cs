using ConsoleAppTest.Exceptions;
using ConsoleAppTest.Interfaces;
using ConsoleAppTest.Models;

namespace ConsoleAppTest.Repositories;

/// <summary>
/// Intentionally not thread-safe yet: this is the seam to stress-test and then fix
/// (per-account locking, ConcurrentDictionary, etc.) during the concurrency exercise.
/// </summary>
public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly Dictionary<Guid, Account> _accounts = new();

    public Account GetById(Guid id)
    {
        if (!_accounts.TryGetValue(id, out var account))
            throw new AccountNotFoundException(id);
        return account;
    }

    public bool TryGetById(Guid id, out Account? account) => _accounts.TryGetValue(id, out account);

    public void Add(Account account)
    {
        if (!_accounts.TryAdd(account.Id, account))
            throw new InvalidOperationException($"Account '{account.Id}' already exists.");
    }

    public IReadOnlyCollection<Account> GetAll() => _accounts.Values.ToList();
}

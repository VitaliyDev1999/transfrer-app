using ConsoleAppTest.Models;

namespace ConsoleAppTest.Interfaces;

public interface IAccountRepository
{
    Account GetById(Guid id);
    bool TryGetById(Guid id, out Account? account);
    void Add(Account account);
    IReadOnlyCollection<Account> GetAll();
}

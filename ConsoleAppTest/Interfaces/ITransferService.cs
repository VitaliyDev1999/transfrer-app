using ConsoleAppTest.Models;

namespace ConsoleAppTest.Interfaces;

public interface ITransferService
{
    TransferResult Transfer(Guid fromAccountId, Guid toAccountId, Money amount);
}

using ConsoleAppTest.Models;
using ConsoleAppTest.Repositories;
using ConsoleAppTest.Services;

var repository = new InMemoryAccountRepository();
var transferService = new TransferService(repository);

var alice = new Account(Guid.NewGuid(), "Alice", new Money(100, "USD"));
var bob = new Account(Guid.NewGuid(), "Bob", new Money(50, "USD"));
repository.Add(alice);
repository.Add(bob);

Console.WriteLine($"Before: Alice={alice.Balance}, Bob={bob.Balance}");

var result = transferService.Transfer(alice.Id, bob.Id, new Money(30, "USD"));
Console.WriteLine($"Transfer 1 (Alice -> Bob, 30 USD): {result}");

var failedResult = transferService.Transfer(alice.Id, bob.Id, new Money(1000, "USD"));
Console.WriteLine($"Transfer 2 (Alice -> Bob, 1000 USD): {failedResult}");

Console.WriteLine($"After: Alice={alice.Balance}, Bob={bob.Balance}");

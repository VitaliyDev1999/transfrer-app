# OOP / SOLID Design Strategy

This is a practical strategy to move from requirements to a clean object-oriented design.

## Strategy

Requirements → Domain Model → Responsibilities → Services → Interfaces → Implementation

## Practical examples of OOP and SOLID

### Encapsulation

Hide internal state; expose behavior instead of raw fields.

```csharp
public class Account
{
    private decimal _balance;

    public decimal Balance => _balance;

    public void Debit(decimal amount)
    {
        if (amount <= 0 || amount > _balance) throw new InvalidOperationException();
        _balance -= amount;
    }
}
```

Bad example: a public settable `Balance` property lets any caller set it to an invalid value directly.

---

### Abstraction

Expose only what the caller needs; hide implementation details behind an interface.

```csharp
public interface IAccountRepository
{
    Account GetById(Guid id);
}
```

The caller works with "get an account by id" and doesn't need to know if it's SQL, in-memory, or a REST call.

---

### Inheritance

Share common structure/behavior through a base type — use sparingly, only for true "is-a" relationships.

```csharp
public abstract class PaymentMethod
{
    public abstract void Process(decimal amount);
}

public class CardPayment : PaymentMethod
{
    public override void Process(decimal amount) { /* charge card */ }
}

public class BankTransferPayment : PaymentMethod
{
    public override void Process(decimal amount) { /* initiate transfer */ }
}
```

Bad example: inheriting `SavingsAccount : CheckingAccount` just to reuse a couple of methods when they aren't really the same kind of thing.

---

### Polymorphism

Call the same operation on different types and let each type behave correctly for itself.

```csharp
void Pay(PaymentMethod method, decimal amount) => method.Process(amount);

Pay(new CardPayment(), 50);
Pay(new BankTransferPayment(), 50);
```

The caller doesn't need `if (type == "card") ... else if (type == "transfer") ...` branching.

---

### SRP (Single Responsibility Principle)

A class should have one reason to change.

Example:

```csharp
public class Account
{
    public decimal Balance { get; private set; }

    public void Debit(decimal amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException();
        if (Balance < amount) throw new InvalidOperationException();
        Balance -= amount;
    }
}

public class TransferService
{
    public void Transfer(Account from, Account to, decimal amount)
    {
        from.Debit(amount);
        to.Credit(amount);
    }
}
```

This is good because each class has one clear concern.

Bad example:

```csharp
public class AccountService
{
    public void TransferAndNotifyAndLogAndSave(Account from, Account to, decimal amount)
    {
        // validation
        // balance update
        // DB save
        // email notification
        // logs
    }
}
```

---

### OCP (Open/Closed Principle)

A class should be open for extension but closed for modification.

Example:

```csharp
public interface ITransferValidator
{
    void Validate(Account from, Account to, decimal amount);
}

public class TransferService
{
    private readonly ITransferValidator _validator;

    public TransferService(ITransferValidator validator)
    {
        _validator = validator;
    }

    public void Transfer(Account from, Account to, decimal amount)
    {
        _validator.Validate(from, to, amount);
        from.Debit(amount);
        to.Credit(amount);
    }
}
```

This is good because new validation rules can be added by adding a new validator instead of changing the transfer logic itself.

Bad example:

```csharp
public class TransferService
{
    public void Transfer(Account from, Account to, decimal amount)
    {
        // if new rule is added, we modify this method again and again
    }
}
```

---

### LSP (Liskov Substitution Principle)

Subtypes should be replaceable for their base types without breaking behavior.

Example:

- `IAccountRepository` has a `GetById` method.
- `InMemoryAccountRepository` and `SqlAccountRepository` should both satisfy the same contract.
- If one implementation throws a different kind of error or behaves unexpectedly, it violates the contract.

Bad example:

- a repository implementation that silently returns null when the interface says it throws a specific domain exception.

---

### ISP (Interface Segregation Principle)

Do not force clients to depend on interfaces they do not use.

Example:

```csharp
public interface IAccountRepository
{
    Account GetById(Guid id);
    void Save(Account account);
}

public interface IAuditRepository
{
    void SaveAuditEntry(string message);
}
```

This is better than one large interface that includes everything.

Bad example:

```csharp
public interface IAccountManager
{
    Account GetById(Guid id);
    void Save(Account account);
    void SendEmail(string to, string body);
    void LogAudit(string message);
    void GenerateReport();
}
```

---

### DIP (Dependency Inversion Principle)

Depend on abstractions, not concrete implementations.

Example:

```csharp
public interface IAccountRepository
{
    Account GetById(Guid id);
}

public class TransferService
{
    private readonly IAccountRepository _repository;

    public TransferService(IAccountRepository repository)
    {
        _repository = repository;
    }
}
```

This is good because the service depends on a contract, not a concrete database class.

Bad example:

```csharp
public class TransferService
{
    private readonly SqlAccountRepository _repository = new();
}
```

---

## Example: ATM

### Requirements

- validate card and PIN
- check available balance
- prevent overdraw
- dispense cash
- record transaction

### Entities / value objects

- validate card and PIN
- check available balance
- prevent overdraw
- dispense cash
- record transaction

### Entities / value objects

- Card
- Account
- Money
- Transaction

### Responsibilities

- Account: check balance, debit, credit
- Card: identify the user/account and validate PIN
- Transaction: record the action and amount
- ATM: dispense cash and manage the session

### Services

- AuthenticationService
- WithdrawalService
- TransactionService

### Interfaces

- IAccountRepository
- ICashDispenser
- ICardValidator

### Implementation

- SqlAccountRepository
- CashDispenser
- CardValidator

---

## Example: ParkingLot

### Requirements

- vehicle enters
- assign a parking spot
- calculate fee on exit
- validate payment
- release spot

### Entities / value objects

- ParkingLot
- ParkingSpot
- Vehicle
- Ticket
- Fee

### Responsibilities

- ParkingLot: tracks spots and occupancy
- Ticket: represents a parking session
- Vehicle: identifies the car
- Fee: value object for price

### Services

- EntryService
- ExitService
- ParkingFeeService
- PaymentService

### Interfaces

- IParkingLotRepository
- IPaymentGateway

### Implementation

- SqlParkingLotRepository
- StripePaymentGateway


# Detailed Strategy

## 1. Requirements

Start with the problem and the rules.

Questions to ask:

- What must be true?
- What is forbidden?
- What are the key business constraints?
- What are the edge cases?

Example: ATM

- card must be valid
- PIN must be correct
- account must have enough funds
- amount must be valid
- cash must be available

---

## 2. Use Cases

Translate the requirements into actual user or system actions.

Examples:

- Withdraw cash
- Deposit cash
- Check balance
- Validate card
- Print receipt
- Cancel transaction

This helps identify responsibilities and keeps the design grounded in behavior, not just nouns.

---

## 3. Entities / Value Objects

Identify the objects in the domain.

### Entities

Entities have identity and lifecycle. They usually represent something in the domain that changes over time.

Examples:

- Account
- Customer
- ParkingLot
- Vehicle
- Ticket

### Value Objects

Value objects describe a value, not identity. They are usually immutable and compare by value.

Examples:

- Money
- Amount
- Fee
- TimeSlot

### Rule of thumb

- If the object has identity and mutable state, it is likely an entity.
- If it is just a value or a description, it is likely a value object.

---

## 4. Responsibilities

This is the most important step in object design.

Ask:

- What should this object know?
- What should this object do?
- What behavior belongs to the object itself?

### Good responsibility split

- Account knows its balance and can debit/credit itself.
- ParkingLot knows if a spot is available.
- Ticket knows which vehicle and time it belongs to.
- TransferService coordinates the move between accounts.

### Bad responsibility split

A god object that knows everything:

- validation logic
- database access
- calculations
- API calls
- rendering
- notifications

That violates SRP and makes the design harder to reason about.

---

## 5. Relationships

Map how objects cooperate.

Examples:

- Account has many Transactions
- ParkingLot has many ParkingSpots
- Vehicle belongs to a Customer
- Ticket belongs to a ParkingLot and vehicle

This helps with:

- ownership
- invariants
- collaboration between objects
- identifying which object should own a behavior

---

## 6. Services

Use services when behavior spans multiple objects or orchestrates a workflow.

Examples:

- TransferService
- PaymentService
- ParkingFeeCalculator
- AuthenticationService

### Service rule

Use a service when the behavior is not naturally part of a single entity.

Examples:

- moving money between accounts is not a single-account responsibility; it belongs in a service
- calculating fee for a vehicle based on duration and rules may be a service
- validating a card and checking funds may be a service or a domain operation, depending on design

---

## 7. Interfaces

Define interfaces to separate business logic from infrastructure.

Examples:

- IAccountRepository
- ICardValidator
- ICashDispenser
- IParkingLotRepository
- IPaymentGateway

### Why this matters

- dependency inversion
- easier testing
- implement different storage or infrastructure without changing the core design
- clearer responsibilities

---

## 8. Implementation

Build concrete classes that satisfy the interfaces.

Examples:

- SqlAccountRepository
- CardValidator
- CashDispenser
- StripePaymentGateway
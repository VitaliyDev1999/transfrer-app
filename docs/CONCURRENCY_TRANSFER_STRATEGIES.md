# Concurrency Strategies for the Transfer Operation

Ways to make `TransferService.Transfer` (debit + credit) thread-safe, beyond a single global lock.

---

## 1. Global lock (current implementation)

Wrap the debit/credit pair in one shared lock object.

```csharp
private readonly object _transferLock = new();

lock (_transferLock)
{
    from.Debit(amount);
    to.Credit(amount);
}
```

Simple and correct, but serializes **all** transfers, even between unrelated account pairs.

---

## 2. Per-account locks, fixed lock order

Lock only the two accounts involved, always in the same order (e.g. by id) to avoid deadlock.

```csharp
var (firstId, secondId) = fromAccountId.CompareTo(toAccountId) < 0
    ? (fromAccountId, toAccountId)
    : (toAccountId, fromAccountId);

var firstLock = GetLockFor(firstId);
var secondLock = GetLockFor(secondId);

lock (firstLock)
{
    lock (secondLock)
    {
        from.Debit(amount);
        to.Credit(amount);
    }
}
```

Needs a lock object per account (e.g. `ConcurrentDictionary<Guid, object>`, or a lock stored on `Account`). Only transfers touching the *same* accounts serialize; unrelated pairs run in parallel.

---

## 3. Optimistic concurrency (version + retry) — implemented in `Account`

No locks. Read the current state, compute the new balance, write only if the state hasn't changed
concurrently; retry on conflict.

`Debit` and `Credit` both mutate `Balance`, so **both** need the same protection — not just `Debit`.
A naive version that CASes only an `_version` counter has a race window: the version bump and the
`Balance` write are two separate steps, so a second thread could read a stale `Balance` in between.
The fix is to CAS one **immutable snapshot** containing balance + version together, shared by both
methods via a single retry helper:

```csharp
private sealed record BalanceState(Money Balance, int Version);
private BalanceState _state;

private void ApplyChange(Func<Money, Money> compute)
{
    while (true)
    {
        var current = Volatile.Read(ref _state);
        var updated = current with { Balance = compute(current.Balance), Version = current.Version + 1 };

        if (Interlocked.CompareExchange(ref _state, updated, current) == current)
            return;
        // lost the race — retry with the latest state
    }
}

public void Debit(Money amount) => ApplyChange(balance =>
{
    if (balance.Amount < amount.Amount) throw new InsufficientFundsException(Id, amount, balance);
    return balance - amount;
});

public void Credit(Money amount) => ApplyChange(balance => balance + amount);
```

`Interlocked.CompareExchange<T>` works on reference types, so the whole `BalanceState` swaps atomically —
balance and version always change together, and there's no gap for a stale read. This is what
`TransferService` now relies on: each `Debit`/`Credit` call is independently thread-safe, so the
global lock is no longer needed there.

Same pattern as DB optimistic locking with a version column, applied in memory. Good under low
contention, no blocking; can retry more under high contention on the same account.

**Note:** this makes each individual balance update safe, but it does not make the whole transfer
(debit + destination credit together) one atomic unit — if the process crashes mid-transfer, or if
credit fails after debit already succeeded, you still need a compensating action or a real transaction
(e.g. once persistence is involved).

---

## 4. `SemaphoreSlim` per account (async-friendly)

`lock` can't span an `await`. If `Transfer` becomes `async` (e.g. calling a DB), use `SemaphoreSlim(1,1)` per account instead of `lock`, same ordering rule as option 2.

```csharp
var semaphore = GetSemaphoreFor(accountId);
await semaphore.WaitAsync();
try
{
    // debit / credit
}
finally
{
    semaphore.Release();
}
```

---

## 5. Single-writer / actor model

Route all operations for a given account through one logical owner (e.g. one `Channel<T>` consumer per account, or a partitioned actor). Only one operation per account executes at a time by construction — no explicit locks.

More infrastructure (queues/dispatcher), but eliminates lock code entirely. This is how many real ledger systems shard write load.

---

## 6. Push it down to the database

Once persistence is involved, don't lock in application memory at all — rely on row-level locks (`SELECT ... FOR UPDATE`) or a version column inside a DB transaction, letting the database serialize conflicting writes. Usually the real production answer once the app has a DB behind it.

---

## Comparison

| Approach | Contention handling | Complexity | Best when |
|---|---|---|---|
| Global lock | Serializes everyone | Lowest | Simplicity > throughput |
| Per-account lock, ordered | Only same-account pairs block | Medium | Best general in-memory answer |
| **Optimistic + retry (current)** | No blocking, retries on conflict | Medium-high | Low contention, high throughput |
| SemaphoreSlim per account | Same as per-account lock, async-safe | Medium | Async/await code paths |
| Actor / single-writer | No shared-state locking at all | Higher (infra) | High-scale ledger systems |
| DB-level locking | DB engine handles it | Depends on schema | Once persistence exists |

## Interview takeaway

The minimum atomic section is the debit+credit pair. A global lock is the simplest correct fix; per-account locking with a fixed order is the standard "better" answer because it only serializes transfers that actually conflict. Optimistic concurrency and DB-level locking are the same idea applied without blocking, and at the persistence layer respectively.

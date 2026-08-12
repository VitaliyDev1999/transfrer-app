# DB Fundamentals

## ACID

ACID is the classic set of guarantees for reliable database transactions:

- A = Atomicity: all work in a transaction succeeds or none of it is applied.
- C = Consistency: the database moves from one valid state to another valid state.
- I = Isolation: concurrent transactions do not interfere in invalid ways.
- D = Durability: once committed, changes survive crashes and restarts.

### Example in a money transfer
A transfer should be one atomic unit:

- debit the source account
- credit the destination account
- commit together as a single transaction

If anything fails in the middle, the transaction rolls back so the system is never left half-updated.

---

## Isolation levels and anomalies

| Isolation level | Dirty read | Non-repeatable read | Phantom read |
|---|---:|---:|---:|
| Read Uncommitted | Yes | Yes | Yes |
| Read Committed | No | Yes | Yes |
| Repeatable Read | No | No | Sometimes |
| Serializable | No | No | No |

### Definitions

- Dirty read: Transaction A updates a row but does not commit. Transaction B reads it before A commits, then A rolls back. B read data that never became real.
- Non-repeatable read: A transaction reads the same row twice and gets different values because another transaction changed it in between.
- Phantom read: A transaction reads the same query twice and gets a different set of rows because another transaction inserted or deleted matching rows in between.

### Interview takeaway
For money movement, you usually want at least read-committed semantics, plus explicit locking or version checks around the affected accounts so concurrent transfers do not create inconsistent balances.

---

## Example A: simple and safe (pessimistic locking)

This is the classic answer for a transfer app when you want the simplest, safest design.

### Pattern

1. Begin transaction.
2. Lock both account rows in a consistent order.
3. Validate source has enough balance.
4. Update source balance.
5. Update destination balance.
6. Commit.
7. If any step fails, roll back.

### Example SQL

```sql
BEGIN;

SELECT id, balance, version
FROM accounts
WHERE id IN ($from_id, $to_id)
ORDER BY id
FOR UPDATE;

-- validate funds in application logic or SQL
-- amount > 0
-- source.balance >= amount

UPDATE accounts
SET balance = balance - $amount
WHERE id = $from_id;

UPDATE accounts
SET balance = balance + $amount
WHERE id = $to_id;

COMMIT;
```

### Why this is safe

- Only the affected rows are locked.
- The source balance is checked and updated while the row is still locked.
- No other transaction can concurrently modify those same accounts in a conflicting way while this transaction is in progress.

### Trade-off

- This is straightforward and safe.
- It can block concurrent transfers and may deadlock if lock ordering is inconsistent.

---

## Optimistic locking with a version column

Optimistic locking is usually the better answer when contention is low and you want high throughput.

### Typical schema

```sql
CREATE TABLE accounts (
  id UUID PRIMARY KEY,
  owner_name TEXT NOT NULL,
  balance NUMERIC(18,2) NOT NULL,
  version INT NOT NULL DEFAULT 0
);
```

### Typical flow

1. Read the account rows and versions.
2. Validate the transfer in application logic.
3. Update both rows using the old version in the `WHERE` clause.
4. If the update affects 0 rows, somebody updated the row first.
5. Retry or fail with a concurrency conflict.

### Example

```sql
-- Read
SELECT id, balance, version
FROM accounts
WHERE id IN ($from_id, $to_id);

-- Attempt update
UPDATE accounts
SET balance = balance - $amount,
    version = version + 1
WHERE id = $from_id
  AND version = $from_version;

UPDATE accounts
SET balance = balance + $amount,
    version = version + 1
WHERE id = $to_id
  AND version = $to_version;
```

### How engineers usually handle conflicts

Usually this pattern:

- read version/value
- compute business logic
- write with optimistic check
- if zero rows updated, detect conflict
- either retry the whole transfer from the latest state, or return a conflict error and let the caller retry

### Why this is common

- low contention in many systems
- fewer database locks
- better throughput than always locking rows

### Trade-off

- more retries and more conflict handling logic
- more complex when multiple rows must be updated atomically

---

## Postgres and isolation levels

Yes, Postgres supports standard SQL isolation levels, and the concepts are the same, but the exact behavior can vary slightly by database implementation.

### PostgreSQL isolation levels

Postgres supports:

- Read Uncommitted
- Read Committed
- Repeatable Read
- Serializable

### Important note
In PostgreSQL, `Read Uncommitted` behaves like `Read Committed` in practice.

That means:

- you do not get true dirty reads in Postgres under `READ UNCOMMITTED`
- the engine effectively uses `READ COMMITTED` semantics

### Common Postgres default

- Default isolation is typically `Read Committed`

This is a good default for many OLTP systems because it avoids dirty reads while allowing reasonable concurrency.

### For money transfer apps in Postgres

A common design is:

- use a transaction for the transfer
- explicit row locking (`SELECT ... FOR UPDATE`) or version checks
- keep the transaction short and atomic

This gives strong correctness without overcomplicating the app.

---

## Transaction design for the money transfer app

This is the interview-ready pattern.

### Step-by-step

1. Begin transaction.
2. Lock the source and destination account rows in a stable order.
3. Read both current balances.
4. Validate business rules:
   - amount > 0
   - same currency
   - source account exists
   - destination account exists
   - source balance >= amount
5. Debit source account.
6. Credit destination account.
7. Commit.
8. If anything fails, roll back.

### SQL example

```sql
BEGIN;

-- Lock rows in a stable order to avoid deadlocks.
SELECT id, balance, version
FROM accounts
WHERE id IN ($from_id, $to_id)
ORDER BY id
FOR UPDATE;

-- Validate business rules in the app or here as SQL checks.
-- Example checks:
-- amount > 0
-- source balance >= amount

UPDATE accounts
SET balance = balance - $amount,
    version = version + 1
WHERE id = $from_id;

UPDATE accounts
SET balance = balance + $amount,
    version = version + 1
WHERE id = $to_id;

COMMIT;
```

### Why this is interview-safe

- The transfer is one atomic transaction.
- No partial state is visible if the transaction fails.
- Lock ordering prevents deadlocks.
- The critical section is just the account updates and validation, not the entire application.

---

## Short interview answer

> For a money transfer, I would treat it as a single atomic database transaction. I would lock or version the affected account rows, validate the source has enough funds, debit one account and credit the other in the same transaction, and then commit. If any step fails, I roll back. The key invariant is that the system must never end in a half-applied transfer or with a negative balance, and I would protect against deadlocks by always locking rows in a stable order.

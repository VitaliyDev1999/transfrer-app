# Interview Prep Plan — Money Transfer Console App

**Interview:** Thursday, ~75–90 min. Live coding + technical conversation + scenarios discussion.
AI assistance allowed *only* during coding, optional, not scored, must stay visible, be ready to explain every line.
**Time available:** tonight + tomorrow evening.

**Focus areas called out by interviewer:**
- [x] 1. Correctness over cleverness (modelling, validation, data types, no partial state)
- [x] 2. Concurrency (race conditions, locking, what needs to be atomic)
- [x] 3. DB fundamentals (ACID, isolation levels, optimistic vs pessimistic locking)
- [x] 4. Systems concepts (stability patterns, event-driven vs request/response, observability, deploy/rollback risk)
- [x] 5. OOP and SOLID (clean boundaries, responsibilities, dependency inversion, extensibility)
- [x] 6. Scope, Trasient, Singleton
- [ ] 7. Idempotency

Why the money-transfer app fits: transferring funds between two accounts is the classic exercise that
forces correct modelling (no negative balances, no double-spend), real concurrency bugs (two transfers
hitting the same account), and real DB questions (how do you make a transfer atomic? what isolation
level? optimistic or pessimistic locking?). One small app, five checkboxes — and the design is
intuitive enough that you can explain the tradeoffs clearly under interview pressure.

---

## Ground rules for practice

- Build **manually first**, then compare with what an agent suggests — you said coding fluency is your
  biggest gap, so don't let the agent type for you tonight. Use it as a reviewer/pair, not an author.
- Keep a running list of things you had to look up — that's your cheat-sheet for tomorrow's review pass.
- Narrate out loud while you code (practice explaining as you go — you'll need to do this live).

---

## Evening 1 (tonight) — Build the core app, break it, fix it (concurrency)

### 1. Design & scaffold (30–40 min, manual)
Minimal domain, but modelled correctly:

- `Money` — value object wrapping `decimal` + currency (never use `float`/`double` for money). Immutable,
  disallow negative construction, overload `+`/`-` with currency checks.
- `Account` — id, owner, `Money Balance`, maybe a `Version`/`RowVersion` for optimistic concurrency later.
  Balance should never be settable directly — only via `Debit`/`Credit` methods that validate.
- `TransferResult` — success/failure + reason (don't throw for expected business failures like
  insufficient funds; reserve exceptions for truly exceptional cases).
- `ITransferService.Transfer(fromId, toId, amount)` — orchestrates: validate → lock → debit → credit → persist.
- `IAccountRepository` — in-memory dictionary first; swap for SQLite/EF later (this is your DIP seam).
- Custom exceptions: `InsufficientFundsException`, `AccountNotFoundException`, `InvalidTransferException`
  (same account, negative/zero amount, currency mismatch).

**SOLID talking points to be ready to explain:**
- SRP: `Money`, `Account`, `TransferService`, `Repository` each own one responsibility.
- OCP/DIP: `ITransferService` depends on `IAccountRepository` abstraction, not a concrete DB.
- LSP: any `IAccountRepository` implementation (in-memory, SQLite) must honor the same contract
  (e.g., not-found behavior, atomicity guarantees).
- ISP: don't force one fat repository interface if reads/writes have different needs.

### 2. Validation & edge cases (15 min)
Write down (and handle) the list before coding transfer logic:
- amount <= 0, source == destination, unknown account id, currency mismatch, insufficient funds,
  overflow (very large amounts), idempotency (what if the same transfer request is sent twice?).

### 3. Concurrency — reproduce a race, then fix it (45–60 min) ⭐ most important part
- Write a test/driver that fires **many concurrent transfers** between the same pair of accounts
  (e.g., 100 tasks each transferring $1 both directions) using `Task.WhenAll` / `Parallel.For`.
- Run it **without any locking** first — observe the balance end up wrong (lost update / race condition).
  Understand *why*: read-modify-write on `Balance` isn't atomic.
- Fix it, and know the tradeoffs of each approach:
  - **Coarse lock per transfer** (`lock` on a shared object) — simplest, kills concurrency.
  - **Per-account locks**, always acquired **in a fixed global order** (e.g., by account id) to avoid
    deadlock — this is the "what section actually needs to be atomic" question: only the
    debit+credit pair needs to be atomic, not the validation or lookup.
  - **`Interlocked`** — only works for simple numeric ops, not enough for multi-field invariants here.
  - **`SemaphoreSlim`** per account if you need async-friendly locking (`lock` can't cross `await`).
  - **Optimistic concurrency** — read version, compute, write with `WHERE version = @old`, retry on
    conflict. Prefer this once you're talking DB, not just in-memory.
- Be ready to explain: deadlock (lock ordering fix), livelock, and why locking *only* the mutation
  (not the whole request) preserves throughput.

### 4. Quick review notes (10 min) — write these into your own words
- `lock` (Monitor) vs `Mutex` (cross-process) vs `SemaphoreSlim` (async-friendly, count > 1 possible)
  vs `Interlocked` (lock-free atomic primitives) vs `ConcurrentDictionary`/`ConcurrentQueue`.
- Race condition vs deadlock vs livelock vs starvation — one-sentence definitions each.
- "Atomic section" = smallest block where an inconsistent intermediate state would be observable/harmful.

---

## Evening 2 (tomorrow) — DB fundamentals + persistence + systems concepts

### 1. Add a real DB layer (45–60 min)
- Swap in-memory repo for SQLite (via EF Core or plain ADO.NET — EF Core is faster to wire up).
- Wrap `Transfer` in a DB transaction (`BeginTransaction`), debit + credit + commit; rollback on failure.
- Implement **both** locking strategies so you can discuss them concretely:
  - **Pessimistic**: `SELECT ... FOR UPDATE` (Postgres) or equivalent row lock, hold it for the
    duration of the transfer transaction.
  - **Optimistic**: add a `RowVersion`/`xmin`/concurrency token column; update
    `WHERE Id=@id AND Version=@v`; if 0 rows affected → retry or fail with a conflict.
- Talk through when you'd pick each: optimistic = low contention, high throughput, retry-friendly;
  pessimistic = high contention, short critical sections, avoids wasted retries but risks blocking/deadlock.

### 2. ACID & isolation levels — drill until fluent
- **A**tomicity, **C**onsistency, **I**solation, **D**urability — one sentence each, with the
  money-transfer example for each (e.g., durability = committed transfer survives a crash).
- Anomalies and which isolation level prevents them:
  | Level | Dirty Read | Non-repeatable Read | Phantom Read |
  |---|---|---|---|
  | Read Uncommitted | possible | possible | possible |
  | Read Committed | prevented | possible | possible |
  | Repeatable Read | prevented | prevented | possible |
  | Serializable | prevented | prevented | prevented |
- Know the default isolation level for the DB you mention (SQL Server: Read Committed;
  Postgres: Read Committed, and note Postgres has no true dirty reads even at Read Uncommitted).
- Be ready for: "what isolation level would you use for the transfer, and why?" — likely
  Read Committed + explicit row locking, or Serializable/optimistic retry if you want to avoid locks.
- Deadlocks in DBs: two transactions locking rows in opposite order → DB detects and aborts one;
  mitigate with consistent lock ordering (same as in-app locking answer).

### 3. Systems concepts cheat-sheet (30 min, read + summarize aloud)
- **Stability patterns**: timeout, retry with backoff + jitter, circuit breaker, bulkhead
  (isolate resource pools so one slow dependency can't take down everything), idempotency keys
  (critical for money transfers — retries must not double-apply).
- **Event-driven vs request/response**: sync = simpler, immediate consistency, tighter coupling,
  latency compounds; async/event-driven = better decoupling & resilience, eventual consistency,
  needs idempotency + ordering/dedup handling, harder to reason about & debug.
- **Observability basics**: logs (structured, correlation/trace id per transfer), metrics
  (latency, error rate, throughput — RED/USE), distributed tracing, alerting on symptoms not causes.
- **Deployment/rollback risk**: DB schema migrations (backward-incompatible column drops are the
  classic footgun), stateful services, in-flight requests during deploy, feature flags/canary vs
  big-bang release, and rollback being unsafe if a migration already ran (forward-fix vs rollback).

### 4. OOP + SOLID review (20–30 min)
- Review the app through the SOLID lens and be ready to explain the design choices out loud.
- Recommended talking points:
  - **Single Responsibility**: `Money`, `Account`, `TransferService`, and repository each own one clear responsibility.
  - **Open/Closed**: the transfer flow should be open to extension (e.g., new validation, new repository implementation) without rewriting core logic.
  - **Liskov Substitution**: a repository implementation must honor the same contract and invariants as any other implementation.
  - **Interface Segregation**: avoid one giant interface; split responsibilities cleanly.
  - **Dependency Inversion**: business logic depends on abstractions (`IAccountRepository`, `ITransferService`) rather than concrete storage.
- Be ready to explain why the design is clearer when behaviour and persistence concerns are separated.
- Be ready to discuss when you would introduce more classes or value objects rather than leaving everything in a single `Program` or service.

### 5. Scenario discussion prep (20 min)
- Prepare 2–3 real examples from your experience for: "tell me about a production incident",
  "a time you found/fixed a race condition", "a risky deployment you managed/avoided".
- Use a short STAR shape (Situation/Task/Action/Result) — 60–90 seconds each, not a monologue.

---

## Thursday, before the interview (short review pass)

- Re-read your own `TransferService`/locking code out loud — you must be able to explain it without notes.
- Skim the ACID/isolation table and the concurrency primitives list above.
- Revisit the SOLID breakdown and explain the architecture in plain English.
- Re-read your 2–3 scenario stories once.
- Confirm your AI assistant panel is visible/allowed if you use it — treat it as a pair, narrate your
  prompts and edits, don't let it write silently.

---

## Stretch goals (only if time remains)

- Idempotency key on `Transfer` requests (dedupe replayed requests) — ties concurrency + DB + systems
  together nicely and is a strong thing to mention unprompted.
- Simple audit log / ledger table (append-only) instead of just mutating balances — more realistic and
  a good SRP/CQRS talking point.
- Unit tests for validation edge cases + one concurrency stress test as an integration test.

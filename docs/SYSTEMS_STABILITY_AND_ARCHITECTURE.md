# Stability Patterns and Event-Driven vs Request/Response

## Stability patterns

These patterns are used to keep a system resilient when dependencies fail or traffic spikes.

### Timeout

Set a maximum wait time for external calls. If the dependency is slow, fail fast instead of blocking the whole request path.

### Retry with backoff + jitter

Retry transient failures, but use exponential delay and randomization so many clients do not retry at the same time.

### Circuit breaker

Stop calling a failing dependency after repeated errors. This prevents cascading failures and gives the dependency time to recover.

### Bulkhead

Isolate resources so one failure does not consume all capacity. For example, separate thread pools or queues for different workloads.

### Rate limiting / throttling

Protect the system from overload by limiting traffic or requests per user, dependency, or service.

### Idempotency

Ensure retries do not create duplicate side effects. This is especially critical for money transfers and payment flows.

### Why these matter

They reduce the chance that one slow or failing dependency takes down a whole service or turns a small issue into a major outage.

---

## Event-driven vs request/response

### Request/response

The caller sends a request and waits for an immediate response.

Good for:

- synchronous user actions
- immediate confirmation
- direct business workflows that need a result now

Trade-offs:

- tighter coupling
- latency can compound across services
- downstream dependency failures directly affect the caller

Example:

- submit transfer request and wait for success/failure confirmation

### Event-driven / asynchronous

A system emits an event and other components react when they can.

Good for:

- decoupled services
- background processing
- retryable side effects
- scaling independent consumers

Trade-offs:

- eventual consistency
- harder to debug
- ordering, deduplication, and idempotency matter

Example:

- transfer submitted -> payment event -> ledger service updates -> notification service sends email

### Practical rule

For the actual authoritative transfer, I would usually prefer a synchronous transaction with strong correctness guarantees. Downstream actions such as notifications, audits, or accounting jobs can be asynchronous if they do not affect the core transfer outcome.

---

## Quick memory list

- Stability patterns: timeout, retry with backoff, circuit breaker, bulkhead, rate limiting, idempotency
- Request/response: simpler, synchronous, immediate result
- Event-driven: decoupled, asynchronous, eventual consistency
- The main design question is whether the system needs immediate correctness or can tolerate delay and eventual consistency
- In money systems, the transfer itself should normally remain atomic and deterministic, while side effects can be decoupled

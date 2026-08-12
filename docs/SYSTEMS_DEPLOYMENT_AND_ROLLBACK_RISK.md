# Deployment and Rollback Risk

## Why this matters

Deployment risk is not only about whether code builds. In production systems, the risk usually comes from changing state, changing contracts, or changing the timing of requests during rollout.

For a money-transfer system, the most risky part is typically not the business logic itself. It is the combination of:

- database schema changes
- in-flight requests during deploy
- inconsistent versions of app code and database schema
- hard-to-reverse data changes
- reliance on downstream services during rollout

---

## High-risk changes

These are the kinds of changes people usually mean when they say a deployment is risky:

- DB migrations that are not backward compatible
- dropping or renaming columns used by app code
- changing a field type without careful compatibility planning
- changing API contracts between services
- changing queue/message formats without versioning
- deploying stateful services without clear rollback strategy
- changing concurrency or locking semantics under load

### Example: schema migration risk

A deployment may look safe in code, but if the app and DB are updated in the wrong order, the system can fail for a period of time or lose data consistency.

Examples:

- app expects a new column that does not exist yet
- migration removes a column before all services are updated
- an index or locking change causes slow queries during a traffic spike

---

## Rollback risk

Rollback is not always simple or safe.

### Rollback is relatively safe when:

- only stateless code is changed
- the change is behind a feature flag
- the schema change is backward compatible
- no data migration already ran
- no in-flight requests have been committed to the new code path

### Rollback is risky when:

- a DB migration already changed data
- the new version wrote data that the old version cannot interpret
- messages were published to queues or downstream systems
- a transaction schema or contract changed in a way that breaks old code
- the system is stateful and has already processed requests under the new logic

### Important principle

A rollback is not just “revert the app code.” In many systems, it is “revert logic while preserving data correctness and operational safety.”

---

## Safe deployment patterns

### 1. Feature flags

Use a flag to disable risky behavior without rolling back the whole deploy.

This is useful when:

- a feature is not fully trusted yet
- the change is broad and not zero-risk
- you want gradual rollout

### 2. Canary releases

Deploy to a small subset of traffic first.

This helps answer:

- is latency acceptable?
- are errors increasing?
- is the new behavior correct under real load?

### 3. Blue/green deployment

Run two environments and flip traffic when ready.

This reduces downtime and gives a fast fallback path.

### 4. Backward-compatible migrations

When doing DB work, prefer migrations that keep old code working while the new code is released.

Common rule:

- add columns before using them
- deploy compatible app logic before removing old behavior
- avoid destructive changes in the same rollout

---

## Operational readiness

A deployment is safer when these are true:

- observability is in place before rollout
- error budgets or service-level alerts are configured
- there are quick rollback steps
- team knows what to check during the first few minutes after deploy
- the change is small and isolated

---

## Interview-ready answer

> Deployment risk is highest when a change affects state, especially databases or contracts between services. The main concerns are partial rollout, incompatible schema changes, and the fact that rollback is not always safe once data has been mutated. In practice, I’d reduce risk with backward-compatible migrations, feature flags, canary releases, and close monitoring. For a money-transfer system, I’d be especially careful with database changes because incorrect migration order or a bad rollback can create inconsistent balances or lost transactions.

---

## Quick memory list

- Risky deploys usually involve state changes, not just app logic
- DB migrations are the classic footgun
- Rollback is safest when data has not changed
- Feature flags and canaries reduce blast radius
- Backward compatibility is often more important than cleverness in deployment

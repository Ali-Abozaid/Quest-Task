# Domain Model Documentation

## Overview

This platform models **financial transactions** using Domain-Driven Design (DDD) with two bounded contexts that communicate exclusively through integration events via a message broker.

---

## Bounded Contexts

### 1. Transactions Context

**Purpose**: Manages the lifecycle of financial transactions from creation to completion.

**Aggregate Root**: `Transaction`

#### Entities
- **Transaction** (Aggregate Root)
  - `Id` (Guid) — unique identifier
  - `Reference` (string) — human-readable transaction reference
  - `Status` (enum) — current lifecycle state
  - `Currency` (string) — currency code (default: EGP)
  - `TotalAmount` (decimal) — computed sum of all item totals
  - `Items` — collection of TransactionItem entities

- **TransactionItem** (Entity, owned by Transaction)
  - `Id` (Guid)
  - `Description` (string) — what the item represents
  - `Amount` (decimal) — unit price
  - `Quantity` (int) — number of units
  - `TotalPrice` (decimal) — computed: Amount × Quantity

#### State Machine

```
         ┌─────────┐
         │  Draft   │ ← Initial state
         └────┬─────┘
              │
     ┌────────┼──────────┐
     │ Submit │           │ Cancel
     ▼        │           ▼
┌──────────┐  │    ┌───────────┐
│ Submitted│  │    │ Cancelled │
└────┬─────┘  │    └───────────┘
     │        │
┌────┼────┐   │
│         │   │
▼         ▼   │
┌─────────┐ ┌──────┐
│Completed│ │Failed│
└─────────┘ └──────┘
```

#### Invariants (Business Rules)
1. **Items can only be added to Draft transactions** — once submitted, the transaction is locked.
2. **Submission requires at least one item** — empty transactions cannot be processed.
3. **Only Draft transactions can be submitted** — prevents double-submission.
4. **Cancellation is allowed for Draft or Submitted states** — but not for Completed or Failed (terminal states).
5. **Completion only from Submitted** — only a submitted transaction awaiting payment can be completed.
6. **Failure only from Submitted** — mirrors completion but for negative outcomes.
7. **TotalAmount is always consistent** — computed from items, never set directly.

#### Domain Events
- `TransactionSubmittedEvent` — triggers cross-context workflow (payment creation)
- `TransactionCompletedEvent` — marks successful completion
- `TransactionCancelledEvent` — marks cancellation

#### Design Decisions
- **Factory Method pattern** (`Transaction.Create()`) ensures valid initial state
- **Private setters** protect aggregate state from external modification
- **Internal constructor** on TransactionItem prevents creation outside the aggregate
- **Rich domain model** — behavior lives in the entity, not in services

---

### 2. Payments Context

**Purpose**: Manages payment processing for submitted transactions.

**Aggregate Root**: `Payment`

#### Entities
- **Payment** (Aggregate Root)
  - `Id` (Guid)
  - `TransactionId` (Guid) — cross-context reference (ID only, no navigation)
  - `Amount` (decimal)
  - `Currency` (string)
  - `Status` (enum) — Pending, Confirmed, Failed
  - `FailureReason` (string?) — populated on failure

#### State Machine

```
┌─────────┐
│ Pending │ ← Initial state
└────┬────┘
     │
┌────┼────────┐
│ Confirm     │ Fail
▼             ▼
┌──────────┐  ┌────────┐
│Confirmed │  │ Failed │
└──────────┘  └────────┘
```

#### Invariants
1. **Payment amount must be positive**
2. **Only Pending payments can be confirmed or failed** — prevents state conflicts
3. **Failure requires a reason** — for auditability
4. **One payment per transaction** — enforced by unique index on TransactionId

#### Domain Events
- `PaymentConfirmedEvent` — notifies Transactions context of success
- `PaymentFailedEvent` — notifies Transactions context of failure

#### Design Decisions
- **Idempotent creation** — `StartPaymentHandler` checks for existing payment before creating
- **Cross-context reference by ID only** — Payment knows `TransactionId` but has no navigation property to Transaction entity (respects bounded context boundaries)

---

## Cross-Context Communication

### Integration Events (via RabbitMQ)

```
Transactions Service                    Payments Service
       │                                      │
       │  TransactionSubmittedIntegrationEvent │
       │ ────────────────────────────────────► │
       │                                      │
       │                           Creates Payment (Pending)
       │                                      │
       │  PaymentConfirmedIntegrationEvent     │
       │ ◄──────────────────────────────────── │
       │                                      │
       │  OR                                  │
       │                                      │
       │  PaymentFailedIntegrationEvent        │
       │ ◄──────────────────────────────────── │
       │                                      │
  Updates Transaction                         │
  (Completed / Failed)                        │
```

### Event Contracts (SharedKernel)
Integration events are defined in a shared kernel project containing:
- `TransactionSubmittedIntegrationEvent`
- `PaymentConfirmedIntegrationEvent`
- `PaymentFailedIntegrationEvent`

Each event includes a `CorrelationId` for distributed tracing.

**Trade-off**: Using a SharedKernel for event contracts introduces coupling between services. In a larger system, we'd use a schema registry or contract-first approach. For this scope, the pragmatic choice reduces complexity while maintaining type safety.

---

## Reliability Patterns

### Outbox Pattern
Domain events are converted to outbox messages within the **same database transaction** as the aggregate state change. A background processor publishes them to RabbitMQ.

**Guarantee**: If the domain state is saved, the integration event **will** be published (at-least-once delivery).

### Inbox Pattern (Idempotent Consumers)
Each consumer checks an inbox table before processing a message. If the `MessageId` exists, the message is skipped.

**Guarantee**: Even if RabbitMQ delivers the same message twice, it will only be processed once.

### Retry & Dead-Letter
- MassTransit consumer-level retries with exponential backoff (3 retries)
- Outbox processor retries failed publishes up to 5 times
- Messages exceeding max retries are effectively dead-lettered (marked with error)

---

## Why These Choices?

| Decision | Rationale |
|----------|-----------|
| **Two bounded contexts** | Transactions and Payments have different lifecycles and can evolve independently |
| **Event-driven communication** | Loose coupling; services don't need synchronous HTTP calls to each other |
| **Outbox over direct publish** | Guarantees consistency between domain state and published events |
| **MassTransit** | Mature .NET library with built-in retry, DLQ, and RabbitMQ support |
| **Separate databases** | True microservice autonomy; each service owns its data |
| **Rich domain model** | Business rules are enforced at the entity level, not scattered in services |

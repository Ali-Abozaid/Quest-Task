# Architecture Documentation

## High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        API Gateway / Clients                      │
│                   (Swagger UI on each service)                    │
└───────────┬──────────────────────────────────┬──────────────────┘
            │                                  │
            ▼                                  ▼
┌───────────────────────┐        ┌───────────────────────┐
│  Transactions Service │        │   Payments Service    │
│     Port: 5100        │        │     Port: 5200        │
│                       │        │                       │
│ ┌───────────────────┐ │        │ ┌───────────────────┐ │
│ │    API Layer      │ │        │ │    API Layer      │ │
│ │  (Controllers)    │ │        │ │  (Controllers)    │ │
│ ├───────────────────┤ │        │ ├───────────────────┤ │
│ │ Application Layer │ │        │ │ Application Layer │ │
│ │ (CQRS/MediatR)    │ │        │ │ (CQRS/MediatR)    │ │
│ ├───────────────────┤ │        │ ├───────────────────┤ │
│ │  Domain Layer     │ │        │ │  Domain Layer     │ │
│ │ (Aggregates/DDD)  │ │        │ │ (Aggregates/DDD)  │ │
│ ├───────────────────┤ │        │ ├───────────────────┤ │
│ │Infrastructure     │ │        │ │Infrastructure     │ │
│ │(EF Core/MassTransit│)│       │ │(EF Core/MassTransit│)│
│ └───────────────────┘ │        │ └───────────────────┘ │
└───────────┬───────────┘        └───────────┬───────────┘
            │                                │
     ┌──────┼──────┐                  ┌──────┼──────┐
     ▼             ▼                  ▼             ▼
┌─────────┐  ┌──────────┐      ┌─────────┐  ┌──────────┐
│Postgres │  │ RabbitMQ │      │Postgres │  │ RabbitMQ │
│(txn_db) │  │          │      │(pay_db) │  │          │
└─────────┘  └──────────┘      └─────────┘  └──────────┘
```

## Clean Architecture Layers

Each service follows **Clean Architecture** (Onion Architecture):

### Domain Layer (Innermost)
- **Zero dependencies** on any framework or infrastructure
- Contains: Entities, Value Objects, Enums, Domain Events, Exceptions, Repository Interfaces
- Dependency direction: Nothing depends outward

### Application Layer
- Contains: Commands, Handlers (use cases), DTOs
- Uses **MediatR** for CQRS pattern
- Depends only on Domain layer
- Defines interfaces (e.g., `IUnitOfWork`) implemented by Infrastructure

### Infrastructure Layer
- Contains: EF Core DbContext, Repositories, MassTransit Consumers, Outbox/Inbox
- Implements interfaces defined in Domain and Application layers
- **Dependency Inversion**: Domain defines `ITransactionRepository`, Infrastructure implements it

### API Layer (Outermost)
- Contains: Controllers, Middleware, DI Configuration
- Thin layer — delegates to Application via MediatR
- Handles cross-cutting: Correlation IDs, Exception handling, Swagger

## Technology Choices

| Technology | Purpose | Justification |
|-----------|---------|---------------|
| **.NET 8** | Runtime | LTS release, excellent performance, mature ecosystem |
| **MediatR** | In-process CQRS | Clean command/handler separation, pipeline behaviors |
| **MassTransit** | Message broker abstraction | Best .NET library for RabbitMQ; built-in retry, DLQ, saga support |
| **RabbitMQ** | Message broker | Reliable, widely adopted, great management UI |
| **PostgreSQL** | Database | Robust, ACID-compliant, excellent for financial data |
| **EF Core** | ORM | Seamless integration with .NET, migration support |
| **Serilog** | Structured logging | JSON-capable, enrichment support, widely adopted |
| **Docker Compose** | Orchestration | Simple multi-container setup for development |

### Why MassTransit over alternatives?

| Framework | Pros | Cons | Decision |
|-----------|------|------|----------|
| **MassTransit** | Mature, large community, built-in outbox, saga support | Slightly opinionated | **Selected** |
| **NServiceBus** | Enterprise-grade, excellent DLQ | Commercial license | Rejected (cost) |
| **Wolverine** | Modern, fast | Newer, smaller community | Rejected (maturity) |
| **Raw RabbitMQ Client** | Full control | Too much boilerplate | Rejected (complexity) |

## Event-Driven Reliability Strategy

### Transactional Outbox Pattern

```
┌──────────────────────────────────────────┐
│           Database Transaction            │
│                                          │
│  1. Save aggregate state                 │
│  2. Save outbox message                  │
│        (same DB transaction)             │
│                                          │
└──────────────────┬───────────────────────┘
                   │
                   │  Background processor
                   │  polls every 2 seconds
                   ▼
┌──────────────────────────────────────────┐
│           OutboxProcessor                 │
│                                          │
│  1. Read unprocessed messages            │
│  2. Publish to RabbitMQ                  │
│  3. Mark as processed                    │
│  4. Retry on failure (max 5 times)       │
│                                          │
└──────────────────────────────────────────┘
```

**Why not MassTransit's built-in outbox?**
We implemented a custom outbox to demonstrate the pattern explicitly and have full control over retry logic and dead-letter handling. In production, MassTransit's `UseEntityFrameworkCoreOutbox()` is recommended.

### Idempotent Consumers (Inbox Pattern)

```
Consumer receives message
        │
        ▼
  ┌─────────────┐     YES
  │ MessageId   ├──────────► Skip (already processed)
  │ in inbox?   │
  └──────┬──────┘
         │ NO
         ▼
  Process message
         │
         ▼
  Record MessageId in inbox
         │
         ▼
  Commit (single transaction)
```

### Retry Strategy
- **Consumer-level**: MassTransit exponential backoff (1s, 3s, 7s)
- **Outbox-level**: Up to 5 retries with error tracking
- **Dead-letter**: Messages exceeding max retries are flagged with errors

## Observability

### Correlation IDs
- Every HTTP request gets/generates a `X-Correlation-ID` header
- Propagated through the middleware pipeline into Serilog logging scope
- Integration events carry a `CorrelationId` field

### Structured Logging (Serilog)
- Console output with structured properties
- Service name enrichment (`Service: TransactionsService`)
- Correlation ID in logging scope
- Key operations logged with relevant context

### Health Checks
- `/health` endpoint on each service
- Checks: PostgreSQL connectivity, RabbitMQ connectivity

## API Design

### Transactions Service (Port 5100)
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/transactions` | Create new transaction |
| POST | `/transactions/{id}/items` | Add item to transaction |
| POST | `/transactions/{id}/submit` | Submit for payment |
| POST | `/transactions/{id}/cancel` | Cancel transaction |
| GET | `/health` | Health check |

### Payments Service (Port 5200)
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/payments/start` | Start payment for transaction |
| POST | `/payments/{id}/confirm` | Confirm payment |
| POST | `/payments/{id}/fail` | Fail payment |
| GET | `/health` | Health check |

## Project Structure

```
├── docker-compose.yml
├── init-databases.sql
├── DOMAIN.md
├── ARCHITECTURE.md
├── README.md
├── EventDrivenPlatform.sln
└── src/
    ├── shared/
    │   └── SharedKernel/               # Integration event contracts
    ├── transactions-service/
    │   ├── TransactionsService.Domain/         # Entities, Events, Interfaces
    │   ├── TransactionsService.Application/    # Commands, Handlers, DTOs
    │   ├── TransactionsService.Infrastructure/ # EF Core, MassTransit, Outbox
    │   ├── TransactionsService.API/            # Controllers, Middleware
    │   └── TransactionsService.Tests/          # Domain + Integration tests
    └── payments-service/
        ├── PaymentsService.Domain/
        ├── PaymentsService.Application/
        ├── PaymentsService.Infrastructure/
        ├── PaymentsService.API/
        └── PaymentsService.Tests/
```

## Trade-offs & Future Considerations

1. **SharedKernel for events**: Creates coupling. Consider schema registry for larger systems.
2. **Polling outbox**: Adds latency (up to 2s). Consider CDC (Change Data Capture) for real-time.
3. **No saga orchestrator**: Current flow is simple choreography. Add saga for complex multi-step workflows.
4. **In-memory test DB**: Integration tests don't test PostgreSQL-specific behavior. Consider Testcontainers.
5. **No API versioning**: Would need versioning strategy for production.
6. **No authentication**: Would add JWT/OAuth2 middleware in production.

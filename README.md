# Event-Driven Financial Transactions Platform

A microservices-based financial transaction platform built with .NET 8, implementing Domain-Driven Design (DDD), Clean Architecture, and event-driven communication via RabbitMQ.

## Architecture Overview

Two independently deployable services communicate through integration events:

- **Transactions Service** (Port 5100) — Manages transaction lifecycle
- **Payments Service** (Port 5200) — Handles payment processing

**Key Patterns**: Outbox Pattern, Idempotent Consumers, CQRS, Domain Events

## Tech Stack

| Component | Technology |
|-----------|-----------|
| Runtime | .NET 8 / ASP.NET Core |
| Database | PostgreSQL 16 |
| Message Broker | RabbitMQ 3 |
| ORM | Entity Framework Core 8 |
| Messaging | MassTransit 8 |
| CQRS | MediatR 12 |
| Logging | Serilog |
| Testing | xUnit, FluentAssertions, Moq |
| Containerization | Docker, Docker Compose |

## Quick Start

### Prerequisites
- Docker & Docker Compose
- .NET 8 SDK (for local development/testing)

### Run with Docker Compose

```bash
# Start all services (PostgreSQL, RabbitMQ, Transactions, Payments)
docker-compose up --build

# Services will be available at:
# Transactions: http://localhost:5100/swagger
# Payments:     http://localhost:5200/swagger
# RabbitMQ UI:  http://localhost:15672 (guest/guest)
```

### Run Locally (Development)

```bash
# Start infrastructure only
docker-compose up postgres rabbitmq

# Run Transactions Service
cd src/transactions-service/TransactionsService.API
dotnet run --urls "http://localhost:5100"

# Run Payments Service (new terminal)
cd src/payments-service/PaymentsService.API
dotnet run --urls "http://localhost:5200"
```

### Run Tests

```bash
# All tests
dotnet test EventDrivenPlatform.sln

# Transactions tests only
dotnet test src/transactions-service/TransactionsService.Tests

# Payments tests only
dotnet test src/payments-service/PaymentsService.Tests
```

## Example Flow (Happy Path)

### Step 1: Create Transaction
```bash
curl -X POST http://localhost:5100/transactions \
  -H "Content-Type: application/json" \
  -d '{"reference": "TXN-001", "currency": "EGP"}'
```

### Step 2: Add Items
```bash
curl -X POST http://localhost:5100/transactions/{id}/items \
  -H "Content-Type: application/json" \
  -d '{"description": "Monthly Subscription", "amount": 150.00, "quantity": 1}'

curl -X POST http://localhost:5100/transactions/{id}/items \
  -H "Content-Type: application/json" \
  -d '{"description": "Processing Fee", "amount": 25.00, "quantity": 2}'
```

### Step 3: Submit Transaction
```bash
# This publishes TransactionSubmitted event
curl -X POST http://localhost:5100/transactions/{id}/submit
```

### Step 4: Payment Auto-Created
The Payments service automatically creates a pending payment when it receives the `TransactionSubmitted` event.

### Step 5: Confirm Payment
```bash
# This publishes PaymentConfirmed event
curl -X POST http://localhost:5200/payments/{paymentId}/confirm
```

### Step 6: Transaction Completed
The Transactions service automatically marks the transaction as `Completed` when it receives the `PaymentConfirmed` event.

## API Endpoints

### Transactions Service (`:5100`)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/transactions` | Create new transaction |
| `POST` | `/transactions/{id}/items` | Add item to transaction |
| `POST` | `/transactions/{id}/submit` | Submit for payment |
| `POST` | `/transactions/{id}/cancel` | Cancel transaction |
| `GET` | `/health` | Health check |

### Payments Service (`:5200`)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/payments/start` | Manually start payment |
| `POST` | `/payments/{id}/confirm` | Confirm payment |
| `POST` | `/payments/{id}/fail` | Fail payment with reason |
| `GET` | `/health` | Health check |

## Event Flow Diagram

```
Transactions Service                 RabbitMQ                  Payments Service
       │                                │                            │
       │ Submit Transaction              │                            │
       │─────► Outbox ──────────────────►│                            │
       │       (TransactionSubmitted)    │────────────────────────────►│
       │                                │                            │ Create Payment
       │                                │                            │
       │                                │ PaymentConfirmed           │
       │◄───────────────────────────────│◄────── Outbox ◄────────────│
       │                                │                            │
       │ Mark Completed                 │                            │
```

## Documentation

- **[DOMAIN.md](DOMAIN.md)** — Domain modeling decisions, aggregates, invariants, state machines
- **[ARCHITECTURE.md](ARCHITECTURE.md)** — System architecture, technology choices, trade-offs

## Project Structure

```
├── docker-compose.yml          # Full stack orchestration
├── init-databases.sql          # Database initialization
├── EventDrivenPlatform.sln     # .NET solution file
├── DOMAIN.md                   # Domain design documentation
├── ARCHITECTURE.md             # Architecture documentation
├── README.md                   # This file
└── src/
    ├── shared/
    │   └── SharedKernel/                       # Integration event contracts
    ├── transactions-service/
    │   ├── TransactionsService.Domain/         # Entities, Events, Business Rules
    │   ├── TransactionsService.Application/    # Commands/Handlers (Use Cases)
    │   ├── TransactionsService.Infrastructure/ # EF Core, MassTransit, Outbox
    │   ├── TransactionsService.API/            # REST Controllers, Middleware
    │   └── TransactionsService.Tests/          # Unit + Integration Tests
    └── payments-service/
        ├── PaymentsService.Domain/
        ├── PaymentsService.Application/
        ├── PaymentsService.Infrastructure/
        ├── PaymentsService.API/
        └── PaymentsService.Tests/
```

## Reliability Features

| Feature | Implementation |
|---------|---------------|
| **Outbox Pattern** | Domain events saved in same DB transaction, published by background processor |
| **Idempotent Consumers** | Inbox table tracks processed message IDs |
| **Retry Policy** | Exponential backoff on consumers (3 retries) + outbox (5 retries) |
| **Dead Letter** | Failed messages flagged after max retries |
| **Correlation IDs** | Propagated across HTTP requests and events |
| **Health Checks** | PostgreSQL + RabbitMQ connectivity checks |
| **Structured Logging** | Serilog with service name and correlation ID enrichment |

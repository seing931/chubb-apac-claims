# Chubb APAC Claims Backend

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-0F766E)](#repository-structure)
[![Messaging](https://img.shields.io/badge/Event%20Streaming-Apache%20Kafka-231F20?logo=apachekafka)](#system--user-function-interaction)
[![Tests](https://img.shields.io/badge/Tests-xUnit-512BD4)](#running--testing)

An ASP.NET Core 10 Web API (`ChubbApacClaims`) for managing APAC insurance claims lifecycles, enforcing domain state transitions and optimistic concurrency, publishing lifecycle events to Apache Kafka, and projecting open reserve exposure.

---

## Table of Contents

- [Repository Structure](#repository-structure)
- [System & User Function Interaction](#system--user-function-interaction)
  - [User Roles & Primary Actions](#1-user-roles--primary-actions)
  - [End-to-End Request & Event Flow](#2-end-to-end-request--event-flow)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Running the API](#running-the-api)
  - [Running & Testing](#running--testing)

---

## Repository Structure

Source, configuration, and test layout inside `ChubbApacClaims/` (excluding `.vs/`, `bin/`, and `obj/` build/IDE artifacts):

```text
ChubbApacClaims/
├── ChubbApacClaims.slnx
├── README.md
├── ChubbApacClaims/
│   ├── Application/
│   │   ├── Abstractions/
│   │   │   ├── IClaimEventPublisher.cs
│   │   │   ├── IClaimRepository.cs
│   │   │   └── IExposureProjectionStore.cs
│   │   ├── Claims/
│   │   │   ├── ClaimLifecycleEvent.cs
│   │   │   └── ClaimMappings.cs
│   │   └── Exposure/
│   │       └── ExposureBucket.cs
│   ├── Contracts/
│   │   ├── Requests/
│   │   │   ├── DecideClaimRequest.cs
│   │   │   ├── PickupClaimRequest.cs
│   │   │   ├── ProvideInfoRequest.cs
│   │   │   ├── RequestInfoRequest.cs
│   │   │   └── SubmitClaimRequest.cs
│   │   └── Responses/
│   │       └── ClaimResponse.cs
│   ├── Controllers/
│   │   ├── ClaimsController.cs
│   │   └── ExposureController.cs
│   ├── Domain/
│   │   ├── Claims/
│   │   │   ├── Claim.cs
│   │   │   ├── ClaimStatus.cs
│   │   │   ├── InfoItem.cs
│   │   │   ├── LineOfBusiness.cs
│   │   │   └── StatusHistoryEntry.cs
│   │   └── Common/
│   │       ├── ConcurrencyException.cs
│   │       ├── DomainException.cs
│   │       └── Money.cs
│   ├── Extensions/
│   │   └── ServiceCollectionExtensions.cs
│   ├── Infrastructure/
│   │   ├── Messaging/
│   │   │   ├── ExposureProjectionConsumer.cs
│   │   │   ├── KafkaClaimEventPublisher.cs
│   │   │   └── NoOpClaimEventPublisher.cs
│   │   └── Persistence/
│   │       ├── InMemoryClaimRepository.cs
│   │       └── InMemoryExposureProjectionStore.cs
│   ├── Middleware/
│   │   └── DomainExceptionHandler.cs
│   ├── Properties/
│   │   └── launchSettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.json
│   ├── ChubbApacClaims.csproj
│   ├── ChubbApacClaims.http
│   └── Program.cs
└── ChubbApacClaims.Tests/
    ├── ChubbApacClaims.Tests.csproj
    ├── Domain/
    │   └── ClaimLifecycleTests.cs
    └── Infrastructure/
        └── InMemoryExposureProjectionStoreTests.cs
```

---

## System & User Function Interaction

Users interact with the system through HTTP endpoints in `ClaimsController` and `ExposureController`, backed by the `Claim` aggregate, `IClaimEventPublisher`, Kafka topics, and `IExposureProjectionStore`.

### 1. User Roles & Primary Actions

| Role | Entry Point / Request Contract | System Interaction |
| :--- | :--- | :--- |
| **Claimant / Submitting User** | `SubmitClaimRequest`, `ProvideInfoRequest` (`ClaimsController`) | Submits new claims with market code, `LineOfBusiness`, policy number, description, and initial `Money` reserve; responds to requested `InfoItem` records to return a claim to review. |
| **Claims Handler / Reviewer** | `PickupClaimRequest`, `RequestInfoRequest`, `DecideClaimRequest` (`ClaimsController`) | Picks up submitted claims, adjusts estimated reserves, requests missing documentation, and approves (`ApprovedForSettlement`) or rejects (`Rejected`) claims while recording `StatusHistoryEntry` audit entries. |
| **Exposure / Reporting Consumer** | `GET` endpoints (`ExposureController`) | Queries aggregated open reserve exposure (`ExposureBucket`) grouped by market, currency, and line of business via `IExposureProjectionStore`. |

### 2. End-to-End Request & Event Flow

```mermaid
sequenceDiagram
    actor User as Claimant / Handler / Analyst
    participant API as ClaimsController / ExposureController
    participant Domain as Claim Aggregate & Repository
    participant Pub as IClaimEventPublisher
    participant Kafka as Kafka Topic
    participant Store as ExposureProjectionConsumer & Store

    User->>API: HTTP Request (Submit / Pickup / Info / Decide)
    API->>Domain: Execute state transition & version check
    alt Invalid Transition or Version Mismatch
        Domain-->>API: DomainException / ConcurrencyException
        API-->>User: RFC 7807 ProblemDetails (DomainExceptionHandler)
    else Valid Transition
        Domain-->>API: Updated Claim (incremented Version)
        API->>Pub: Publish ClaimLifecycleEvent
        alt Kafka:Enabled = true
            Pub->>Kafka: Produce ClaimLifecycleEvent
            Kafka->>Store: Consume event & deduplicate EventId
            Store->>Store: Update ExposureBucket projection
        else Kafka:Enabled = false
            Pub-->>API: NoOpClaimEventPublisher (local dev mode)
        end
        API-->>User: ClaimResponse (200 OK / 201 Created)
    end

    User->>API: Query Exposure (ExposureController)
    API->>Store: GetExposureAsync(marketCode)
    Store-->>API: IReadOnlyList<ExposureBucket>
    API-->>User: Aggregated Exposure Response
```

1. **HTTP Request & Exception Handling:** Clients call `ClaimsController` or `ExposureController`. Invalid state transitions throw `DomainException` and stale claim versions throw `ConcurrencyException`; both are translated into standardized HTTP problem responses by `DomainExceptionHandler`.
2. **Domain State & Concurrency Enforcement:** `Claim` validates lifecycle state transitions (`Submitted` → `UnderReview` → `InfoRequested` / `ApprovedForSettlement` / `Rejected` → `Settled`), updates `StatusHistoryEntry` and `Money` values, and increments version numbers in `InMemoryClaimRepository`.
3. **Event Publishing:** `ClaimMappings` creates a `ClaimLifecycleEvent` and dispatches it via `IClaimEventPublisher`—using `KafkaClaimEventPublisher` when Kafka is enabled or `NoOpClaimEventPublisher` for local runs without a broker.
4. **Projection & Exposure Querying:** When Kafka is active, `ExposureProjectionConsumer` consumes lifecycle events and updates `InMemoryExposureProjectionStore` with idempotent event deduplication (`TryMarkProcessedAsync`) so `ExposureController` can serve up-to-date `ExposureBucket` readouts.

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- *(Optional)* Apache Kafka broker when running with `Kafka:Enabled = true`

### Running the API

1. Configure `Kafka:Enabled` in `ChubbApacClaims/appsettings.Development.json` (`false` uses `NoOpClaimEventPublisher` for standalone local testing).
2. Run the API project:
   ```bash
   dotnet run --project ChubbApacClaims/ChubbApacClaims.csproj
   ```
3. Open Swagger UI in development at `/swagger` (backed by `/openapi/v1.json`) or use `ChubbApacClaims/ChubbApacClaims.http`.

### Running & Testing

Execute the xUnit test suite covering `Claim` state transitions, version concurrency conflicts, and `InMemoryExposureProjectionStore` deduplication/aggregation:

```bash
dotnet test
```
# Chubb APAC Claims Platform

An enterprise-grade regional insurance claims management platform built for **Chubb APAC** across **SG**, **HK**, **MY**, **TH**, **AU**, and **JP**. The platform delivers a unified dual-persona experience (**Claimant Portal** and **Staff Workbench**) powered by an **Angular 22** signals-driven frontend, a **.NET 10 Core Web API** backend, **Microsoft SQL Server (SSMS 21)** persistence, and real-time **SignalR + Kafka Outbox** event streaming.

---

## Architecture Overview

```text
┌────────────────────────────────────────────────────────────────────────────┐
│                         Angular 22 Frontend (:4200)                        │
│  ┌─────────────────────┐  ┌─────────────────────┐  ┌────────────────────┐  │
│  │   Claimant Portal   │  │   Staff Workbench   │  │  Kafka Inspector   │  │
│  │      (/claims)      │  │    (/workbench)     │  │   (Live Stream)    │  │
│  └──────────┬──────────┘  └──────────┬──────────┘  └─────────▲──────────┘  │
│             └────────────────────────┼───────────────────────┘             │
│                                      ▼                                     │
│                     ClaimsStore & AuthStore (Signals)                      │
└──────────────────────────┬───────────────────────────▲─────────────────────┘
                           │ REST (/api/claims)        │ SignalR (/hubs)
                           ▼                           │
┌────────────────────────────────────────────────────────────────────────────┐
│                   .NET 10 Core Web API Backend (:5080)                     │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │ Controllers: ClaimsController (/api/claims)                          │  │
│  ├──────────────────────────────────────────────────────────────────────┤  │
│  │ Services & Contracts: ClaimsWorkflowService + Dtos & Request Models  │  │
│  ├──────────────────────────────────────────────────────────────────────┤  │
│  │ Domain & Persistence: Claim, ClaimRfi, KafkaOutboxEvent + AppDbContext │  │
│  ├──────────────────────────────────────────────────────────────────────┤  │
│  │ Real-Time Hubs: ClaimsEventsHub + SignalREventBroadcaster            │  │
│  └───────────────────────────────────┬──────────────────────────────────┘  │
└──────────────────────────────────────┼─────────────────────────────────────┘
                                       ▼
┌────────────────────────────────────────────────────────────────────────────┐
│               Microsoft SQL Server (SSMS 21) — ChubbApacClaimsDb           │
│          [dbo.Claims]   ·   [dbo.ClaimRfis]   ·   [dbo.KafkaEvents]        │
└────────────────────────────────────────────────────────────────────────────┘
```

---

## Repository Structure

### 1. Frontend (`chubb-apac-claims/`)
```text
chubb-apac-claims/
├── angular.json                       # Angular CLI & proxy configuration
├── proxy.conf.json                    # Dev proxy (/api & /hubs -> :5080)
└── src/
    ├── styles.css                     # Global CSS design tokens & shared controls
    └── app/
        ├── app.component.ts           # Shell header, CHUBB branding & persona switcher
        ├── app.config.ts              # Router & provideHttpClient(withInterceptors(...))
        ├── app.routes.server.ts       # Client render mode configuration
        ├── core/
        │   ├── auth/                  # AuthStore, active persona & APAC market metadata
        │   └── layout/                # KafkaInspectorComponent (live stream viewer)
        ├── domains/
        │   └── claims/
        │       ├── data-access/       # ClaimsStore & ClaimsApiService
        │       └── models/            # Claim, ClaimStatus, ClaimLine & KafkaTopic models
        └── features/
            ├── claimant-portal/     # FNOL submission, RFI alerts & live claim tracker
            └── staff-workbench/     # Exposure KPIs, market/status filters & triage queue
```

### 2. Backend (`backend/`)
```text
backend/
├── ChubbApacClaims.slnx               # .NET solution file
└── ChubbApacClaims/                   # ASP.NET Core 10 Web API project
    ├── ChubbApacClaims.csproj         # NuGet packages (EF Core SQL Server, SignalR, Kafka, OpenAPI)
    ├── ChubbApacClaims.http           # HTTP request scratchpad for API testing
    ├── Program.cs                     # DI registration, CORS, EF Core & SignalR hub mapping
    ├── appsettings.json               # Base configuration & SQL Server connection string
    ├── appsettings.Development.json   # Development environment overrides
    ├── Properties/
    │   └── launchSettings.json        # Local launch profiles & listening ports
    ├── Controllers/
    │   └── ClaimsController.cs        # REST endpoints under /api/claims
    ├── Data/
    │   ├── AppDbContext.cs            # EF Core DbContext (Claims, ClaimRfis, KafkaEvents)
    │   └── Enums.cs                   # ApacMarket, ClaimLine, ClaimStatus
    ├── Dtos/
    │   ├── ClaimDto.cs                # Claim response DTO
    │   ├── KafkaEventDto.cs           # Kafka/SignalR event payload DTO
    │   ├── RfiDto.cs                  # Open RFI response DTO
    │   └── Request/                   # SubmitFnolRequest, AssignRequest, IssueRfiRequest,
    │                                  # FulfillRfiRequest, DecideClaimRequest
    ├── Entities/
    │   ├── Claim.cs                   # Claim entity & workflow state transitions
    │   ├── ClaimRfi.cs                # RFI entity & fulfillment methods
    │   └── KafkaOutboxEvent.cs        # Outbox event record persisted to SQL Server
    ├── Hubs/
    │   ├── ClaimsEventsHub.cs         # SignalR hub (/hubs/claims-events)
    │   └── SignalREventBroadcaster.cs  # Broadcasts KafkaEventDto to connected clients
    └── Services/
        ├── ClaimsWorkflowService.cs   # FNOL, assignment, RFI & adjudication orchestration
        ├── IClaimsRepository.cs       # Repository contract for claims & outbox events
        └── IEventBroadcaster.cs       # Event broadcasting abstraction
```

---

## End-to-End User & System Interaction Flow

1. **Persona Switching (`AppComponent` $\leftrightarrow$ `AuthStore`):**
   * Switching between **Claimant Portal** (`/claims`) and **Staff Workbench** (`/workbench`) updates `AuthStore.persona()` and swaps active views while keeping a unified domain state and persistent event inspector.
2. **First Notice of Loss — FNOL (`ClaimantPortalComponent` $\rightarrow$ `POST /api/claims`):**
   * Submitting a claim persists a new `Claim` in SQL Server (`Status = TRIAGE`), calculates an initial `FraudScore` and 24-hour `SlaDueAt`, writes `claims.fnol.submitted` and `claims.triage.scored` to `dbo.KafkaEvents`, and broadcasts both via SignalR.
3. **Workload Triage & Ownership (`StaffWorkbenchComponent` $\rightarrow$ `PATCH /api/claims/{id}/assign`):**
   * Officers filter across all 6 APAC markets and statuses, monitor normalized USD exposure, and click **Pick Up** to claim ownership (`UNDER_ASSESSMENT`).
4. **Request for Information Loop (`POST /api/claims/{id}/rfi` $\leftrightarrow$ `POST /api/claims/{id}/rfi/fulfill`):**
   * Issuing an RFI transitions the claim to `RFI_PENDING` and surfaces an **Action Required** alert card on the Claimant Portal (`claims.rfi.requested`). Submitting the requested reference closes the RFI, returns the claim to `UNDER_ASSESSMENT`, and emits `claims.rfi.fulfilled`.
5. **Final Adjudication (`POST /api/claims/{id}/decision`):**
   * Clicking **Settle** or **Reject** finalizes the claim (`SETTLED` or `REJECTED`), recalculates **Total Open Exposure (USD Equiv.)**, and publishes `claims.decision.issued` to the live stream.

---

## Local Development Setup

### Prerequisites
* **Node.js 22+** & **Angular CLI 22**
* **.NET 10 SDK**
* **Microsoft SQL Server** & **SQL Server Management Studio (SSMS) 21**

### Step 1: Initialize the SQL Server Database
1. Open **SSMS 21** and connect to your local SQL Server instance (`localhost`).
2. Create `ChubbApacClaimsDb` and its tables (`Claims`, `ClaimRfis`, `KafkaEvents`)—or run EF Core migrations / SQL DDL—and seed initial APAC records if desired.

### Step 2: Run the .NET 10 Core Web API
1. Verify the connection string in `backend/ChubbApacClaims/appsettings.json` (or `appsettings.Development.json`):
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Database=ChubbApacClaimsDb;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
2. Start the API:
   ```bash
   cd backend/ChubbApacClaims
   dotnet run
   ```
   *(Confirm the HTTP listening port in `Properties/launchSettings.json`, e.g., `http://localhost:5080`, matches `proxy.conf.json`.)*

### Step 3: Run the Angular 22 Frontend
```bash
cd chubb-apac-claims
npm install
npm start
```
* **Claimant Portal:** `http://localhost:4200/claims`
* **Staff Workbench:** `http://localhost:4200/workbench`
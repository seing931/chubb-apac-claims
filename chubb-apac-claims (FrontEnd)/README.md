# Chubb APAC Claims Platform

An Angular enterprise claims management application supporting regional APAC insurance operations across **SG**, **HK**, **MY**, **TH**, **AU**, and **JP**. The platform provides dual-persona workflows for policyholders and claims operations staff, backed by client-side mock APIs (MSW) and a live Kafka event stream inspector.

---

## Repository Structure

Based on the `chubb-apac-claims` workspace archive :

```text
chubb-apac-claims/
├── .editorconfig
├── .gitignore
├── .prettierrc
├── .vscode/
│   ├── extensions.json
│   ├── launch.json
│   ├── mcp.json
│   └── tasks.json
├── angular.json
└── src/                               # Application source (components, stores, routes, styles)
    ├── app/
    │   ├── app.component.ts           # Root shell, top bar, persona switcher & router outlet
    │   ├── app.routes.server.ts       # Server/client render mode configuration
    │   ├── core/
    │   │   ├── auth/                  # AuthStore, persona switching & APAC market metadata
    │   │   ├── events/                # KafkaEventBusService for async event streaming
    │   │   └── layout/                # KafkaInspectorComponent for live event monitoring
    │   ├── domains/
    │   │   └── claims/
    │   │       ├── data-access/       # ClaimsStore (signals, filtering, KPIs & triage actions)
    │   │       └── models/            # Claim, ClaimStatus, ClaimLine & KafkaTopic definitions
    │   └── features/
    │       ├── claimant-portal/     # FNOL submission, RFI responses & claimant claim tracker
    │       └── staff-workbench/     # Exposure KPIs, filters & staff triage queue
    └── styles.css                     # Global CSS custom properties & shared UI controls
```

---

## User & System Function Interaction

The platform connects **Claimant** and **Staff** user actions through reactive Angular signals (`AuthStore` and `ClaimsStore`), asynchronous Kafka-style topic events (`KafkaEventBusService`), and real-time visibility in the `KafkaInspectorComponent`.

### 1. Persona Switching & Navigation (`AppComponent` ↔ `AuthStore`)
* **User Action:** Switches between **Claimant Portal** (`/claims`) and **Staff Workbench** (`/workbench`) in the top navigation bar.
* **System Interaction:** `AppComponent.switchRole()` updates the active persona in `AuthStore`, navigates via Angular Router, and scopes visible claims, actions, and active APAC market context.

### 2. First Notice of Loss — FNOL (`ClaimantPortalComponent` ↔ `ClaimsStore` ↔ `KafkaEventBusService`)
* **User Action:** Selects an APAC market and currency (`SG`, `HK`, `MY`, `TH`, `AU`, `JP`), cover line (`MOTOR` or `PROPERTY`), incident location, estimated loss, and incident summary, then submits the claim.
* **System Interaction:** `ClaimantPortalComponent.createClaim()` dispatches `store.submitFnol()`, appends the new claim to `ClaimsStore`, updates claimant and staff views reactively, and emits event traffic (such as `claims.fnol.submitted` and `claims.triage.scored`) visible in `KafkaInspectorComponent`.

### 3. Staff Triage, RFI & Settlement (`StaffWorkbenchComponent` ↔ `ClaimsStore` ↔ `KafkaEventBusService`)
* **User Action:** Filters the queue by **Market** and **Status**, inspects fraud scores, reserve amounts, SLA deadlines, and assignees, and triggers **Pick Up**, **Request Info (RFI)**, **Settle**, or **Reject**.
* **System Interaction:**
  * **Pick Up (`assignToMe`):** Assigns the claim to the active staff user (`auth.currentUserId()`).
  * **Request Info (`issueRfi`):** Moves the claim into an RFI state with a prompt, surfaces an **Action Required** alert card in `ClaimantPortalComponent`, and emits `claims.rfi.requested`.
  * **Settle / Reject (`decideClaim`):** Updates claim status, recalculates **Total Open Exposure (USD Equiv.)** and **Queue Volume**, and publishes decision events (`claims.decision.issued`).

### 4. Claimant RFI Fulfillment (`ClaimantPortalComponent` ↔ `ClaimsStore`)
* **User Action:** Enters a document reference or statement in the **Action Required** banner and clicks **Submit Info**.
* **System Interaction:** `ClaimantPortalComponent.submitRfi()` calls `store.fulfillRfi(claimId, note)`, clears the input state, updates the claim status in `ClaimsStore`, and publishes `claims.rfi.fulfilled` to the event stream.

### 5. Async Event Stream Monitoring (`KafkaInspectorComponent`)
* **User Action:** Filters events by topic (`All Topics (claims.*)` or specific `claims.*` topics), collapses or expands the stream body, or clears captured events.
* **System Interaction:** `KafkaInspectorComponent` reacts to incoming events and updates filtered counts, topic badges, partition keys, markets, timestamps, and JSON payloads in real time.

---

## Development Setup

```bash
npm install
npm start
```

Open `http://localhost:4200/claims` for the Claimant Portal or `http://localhost:4200/workbench` for the Staff Workbench.
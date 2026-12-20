<div align="center">

# 🛵 OrderFlow

**A full-stack food delivery platform: event-driven .NET 10 backend + React frontend, with live order tracking.**

Customers order, restaurants cook, couriers deliver, and everyone sees each step **live**.

[![CI/CD](https://github.com/Kiyana-Kiyani/OrderFlow/actions/workflows/github-ci-cd.yml/badge.svg)](https://github.com/Kiyana-Kiyani/OrderFlow/actions/workflows/github-ci-cd.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-strict-3178C6?logo=typescript&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-MassTransit-FF6600?logo=rabbitmq&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-live%20updates-0078D4)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Azure](https://img.shields.io/badge/Azure-Container%20Apps%20%2B%20Static%20Web%20Apps-0078D4?logo=microsoftazure&logoColor=white)

### 🌐 [Live demo: orderflow.kiyanakiyani.de](https://orderflow.kiyanakiyani.de)

**Try it in one click:** pick *Customer*, *Restaurant owner* or *Courier* on the home page. No sign-up, and the demo stores no personal data.

<sub>Runs on a free Azure setup that sleeps when idle: the first load can take up to a minute, then it is fast.</sub>

[What it does](#-what-it-does) ·
[Architecture](#-architecture) ·
[Life of an order](#-life-of-an-order) ·
[Design decisions](#-design-decisions) ·
[Testing](#-testing) ·
[CI/CD & deployment](#-cicd--deployment) ·
[Run it locally](#-run-it-locally)

</div>

---

## 📌 At a glance

| | |
|---|---|
| **Type** | Full-stack web app: REST API, 2 background workers, React single-page app |
| **Backend** | .NET 10 · ASP.NET Core · EF Core · SQL Server · MediatR · FluentValidation |
| **Messaging** | RabbitMQ via MassTransit, with the **transactional outbox** and idempotent consumers |
| **Real time** | SignalR hub with role-based groups and a Redis backplane |
| **Frontend** | React 19 · TypeScript (strict) · Vite · TanStack Query · React Router · Tailwind CSS · shadcn/ui |
| **Security** | ASP.NET Core Identity · JWT + refresh-token rotation · role and resource-based authorization · rate limiting |
| **Quality** | 175+ automated tests, including integration tests on **real** SQL Server, Redis and RabbitMQ (Testcontainers) |
| **Delivery** | GitHub Actions → Docker images on GHCR → **automatic deploy** to Azure Container Apps (OIDC, health-checked); frontend on Azure Static Web Apps |
| **Infrastructure** | **Terraform** (Container Apps, Azure SQL, Static Web Apps) on a **Bicep** bootstrap (state storage, deploy roles); `plan` on every PR |

---

## ✨ What it does

Four roles, three of them with their own screens:

```mermaid
flowchart LR
    OF(("🛵<br/>OrderFlow"))

    OF --> C(["👤 Customer"]):::customer
    OF --> O(["👩‍🍳 Owner"]):::owner
    OF --> K(["🛵 Courier"]):::courier
    OF --> A(["🛡️ Admin"]):::admin

    C --- C1["Browse restaurants & menus<br/>Cart & checkout<br/>Live order timeline<br/>Cancel an unpaid order"]:::customer
    O --- O1["Incoming orders, live<br/>Accept · Reject · Ready<br/>Edit menu & prices<br/>Open / close restaurant"]:::owner
    K --- K1["Go online / offline<br/>Claim nearby jobs<br/>Pick up → Deliver<br/>Share location"]:::courier
    A --- A1["Create restaurants<br/>Manage user roles"]:::admin

    classDef customer fill:#E0F7FA,stroke:#0097A7,color:#004D57
    classDef owner fill:#FFF3E0,stroke:#FB8C00,color:#7A3E00
    classDef courier fill:#E8F5E9,stroke:#43A047,color:#1B5E20
    classDef admin fill:#F3E5F5,stroke:#8E24AA,color:#4A148C
```

| Customer | Restaurant owner | Courier |
|---|---|---|
| Browse 8 Berlin demo restaurants | See paid orders the moment they arrive | Toggle availability |
| Cart that survives a refresh | Accept, reject (with a reason), mark ready | See jobs near you, refreshed live |
| Checkout with server-side validation errors shown per field | Add dishes, change prices, mark sold out | Claim a job (first courier wins, others get a clear message) |
| Order page with a **7-step timeline** that updates itself | Open or close the restaurant, edit its details | Picked up → Delivered |
| Paged order history | Live list, no refresh needed | Edit name and vehicle |

---

## 🏗️ Architecture

A **modular monolith API** plus **two event-driven workers**. They talk through RabbitMQ, so payment and courier matching run in the background and the API stays fast. Locally, all services write structured logs to **Seq**. The API exposes `/health/live` and `/health/ready` (checks SQL Server).

```mermaid
flowchart LR
    SPA["🖥️ React SPA<br/>TanStack Query<br/>SignalR client"]

    subgraph Backend["⚙️ OrderFlow backend"]
        API["OrderFlow.Api<br/>REST + SignalR hub"]
        PAY["💳 Payment worker<br/>simulated charge"]
        COU["🛵 Courier worker<br/>finds nearby couriers"]
    end

    SQL[("SQL Server<br/>data + outbox / inbox")]
    MQ{{"RabbitMQ<br/>MassTransit"}}
    REDIS[("Redis<br/>courier GEO index<br/>SignalR backplane")]

    SPA <-- "REST (JWT) · WebSocket" --> API
    API --> SQL
    API <-- "events" --> MQ
    MQ <--> PAY
    MQ <--> COU
    COU --> REDIS
    API --> REDIS

    classDef box fill:#E0F7FA,stroke:#0097A7,color:#004D57
    classDef store fill:#FFF3E0,stroke:#FB8C00,color:#7A3E00
    class SPA,API,PAY,COU box
    class SQL,MQ,REDIS store
```

### Clean Architecture

Business rules live in the middle and know nothing about databases, queues or HTTP. Arrows point to what a project depends on.

```mermaid
flowchart LR
    API["🌐 Api<br/>controllers · middleware · hub"]
    INF["🔌 Infrastructure<br/>EF Core · Identity · MassTransit · Redis"]
    APP["🧠 Application<br/>MediatR handlers · validators · interfaces"]
    DOM["💎 Domain<br/>aggregates · state rules · exceptions"]
    CON["📨 Contracts<br/>integration events"]
    W["🤖 Workers<br/>Payment · Courier"]

    API --> APP
    API --> INF
    INF --> APP
    APP --> DOM
    INF --> CON
    W --> CON

    style DOM fill:#FFF3E0,stroke:#FB8C00,color:#7A3E00
    style APP fill:#E0F7FA,stroke:#0097A7,color:#004D57
```

<details>
<summary><b>📁 Project structure</b></summary>

```text
OrderFlow/
├── Src/
│   ├── OrderFlow.Domain/            # Aggregates, entities, enums, domain exceptions
│   ├── OrderFlow.Application/       # MediatR commands/queries, validators, pipeline behaviors
│   ├── OrderFlow.Infrastructure/    # EF Core, Identity, MassTransit consumers, Redis, seeding
│   ├── OrderFlow.Contracts/         # Integration events shared by API and workers
│   ├── OrderFlow.Api/               # Controllers, auth endpoints, SignalR hub, middleware
│   ├── OrderFlow.Workers.Payment/   # Simulated payment processing
│   └── OrderFlow.Worker.Courier/    # Courier matching with Redis GEO search
├── Tests/
│   ├── OrderFlow.UnitTests/         # Domain rules and handlers (xUnit, Moq, FluentAssertions)
│   ├── OrderFlow.IntegrationTests/  # Full API tests on real containers (Testcontainers)
│   ├── OrderFlow.Workers.Payment.Tests/
│   └── OrderFlow.Worker.Courier.Tests/
├── frontend/                        # React + TypeScript SPA (Vite)
│   └── src/
│       ├── api/        # typed API calls + TanStack Query hooks
│       ├── auth/       # AuthProvider, role guard
│       ├── cart/       # reducer-based cart, saved in localStorage
│       ├── realtime/   # SignalR hook, location sharing
│       ├── pages/      # one file per route
│       └── components/ # feature components + shadcn/ui
├── infra/
│   ├── bicep/          # bootstrap: Terraform state storage + GitHub deploy roles
│   └── terraform/      # Container Apps, Azure SQL, Static Web Apps
└── .github/workflows/  # CI/CD
```

</details>

---

## 🔄 Life of an order

From "Place order" to "Delivered", across 3 users, 3 services and 2 message hops:

```mermaid
sequenceDiagram
    autonumber
    actor C as 👤 Customer
    participant API as OrderFlow.Api
    participant DB as SQL Server
    participant MQ as RabbitMQ
    participant PAY as Payment worker
    participant COU as Courier worker
    actor O as 👩‍🍳 Owner
    actor K as 🛵 Courier

    C->>API: POST /orders
    API->>DB: save order + OrderPlaced event (one transaction)
    API-->>C: 201 Created
    DB--)MQ: outbox publishes OrderPlaced
    MQ->>PAY: OrderPlaced
    PAY--)MQ: PaymentSucceeded
    MQ->>API: PaymentSucceeded
    API-->>C: 🔔 status "Created" (paid)
    API-->>O: 🔔 ReceiveNewOrder

    O->>API: Accept
    API-->>C: 🔔 "Preparing"
    O->>API: Ready for pickup
    API--)MQ: OrderReadyForPickup
    MQ->>COU: find couriers nearby (Redis GEO)
    COU-->>K: 🔔 ReceiveAvailableOrder

    K->>API: Accept job
    API-->>C: 🔔 "A courier is on the way"
    K->>API: Picked up
    API-->>C: 🔔 "OutForDelivery"
    K->>API: Delivered
    API-->>C: 🔔 "Delivered"
    API-->>O: 🔔 order delivered
```

### Order state machine

The `CustomerOrder` aggregate owns these rules. An invalid move throws a domain exception, which the API turns into a `409 Conflict` with a clear message.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Created: customer places order
    Created --> Cancelled: payment declined
    Created --> Cancelled: customer cancels (unpaid only)
    Created --> Cancelled: restaurant rejects (refund required)
    Created --> Preparing: restaurant accepts (paid only)
    Preparing --> ReadyForPickup: kitchen done
    ReadyForPickup --> ReadyForPickup: courier claims job
    ReadyForPickup --> OutForDelivery: courier picks up
    OutForDelivery --> Delivered: courier delivers
    Delivered --> [*]
    Cancelled --> [*]
```

---

## 🧭 Design decisions

| Problem | Decision | Why |
|---|---|---|
| A message could be lost if the app crashes between "save order" and "publish event" | **Transactional outbox** (MassTransit + EF Core) | Event and data are saved in one transaction, then published, so the DB and the queue can't disagree |
| RabbitMQ can deliver the same message twice | **Inbox + idempotent consumers** | Processing a duplicate has no effect |
| Two couriers claim the same job at the same moment | **Optimistic concurrency** (`RowVersion`) | The second save fails and that courier gets a `409` "already claimed" |
| Business rules spread across controllers | **Rich domain model** (`CustomerOrder` owns its transitions) | One place to read and test every rule |
| Cross-cutting checks in every handler | **MediatR pipeline behaviors** | Validation and performance logging run once, for all requests |
| Live updates must never break a request | **Best-effort notifications after commit** | The DB is the source of truth; clients reload the order after reconnecting |
| Users must only receive their own events | **SignalR groups per role** (`Customer_{id}`, `Restaurant_{id}`, `Courier_{id}`) | Groups are chosen on the server from the token, not by the client |
| Times shown in the wrong time zone | **One EF convention marks every `DateTime` as UTC** | JSON always ends with `Z`, so browsers convert correctly |
| UI shows stale data after a change | **TanStack Query cache invalidation** | Every write and every SignalR event refreshes exactly the affected queries |

---

## 🖥️ Frontend

Built to look and behave like a real product, not a demo page.

```mermaid
flowchart LR
    subgraph UI["React components"]
        P["Pages & components"]
    end
    subgraph State["State"]
        Q["TanStack Query<br/>server state + cache"]
        R["useReducer cart<br/>(localStorage)"]
        A["AuthContext<br/>current user + roles"]
    end
    subgraph IO["Talking to the backend"]
        F["api.ts<br/>Bearer token · ProblemDetails errors<br/>one refresh on 401, then retry"]
        S["SignalR hook<br/>events → invalidate queries"]
    end

    P --> Q
    P --> R
    P --> A
    Q --> F
    S -. "invalidate" .-> Q
    F -- "REST" --> B[("OrderFlow.Api")]
    S -- "WebSocket" --> B
```

- **Server state with TanStack Query:** loading, error and empty states on every screen. Paging keeps the previous page on screen while the next one loads.
- **Typed API layer:** every endpoint has a TypeScript type. Server validation errors (`ProblemDetails`) are shown next to the right form field.
- **Token refresh:** on a `401`, the client refreshes **once** (parallel requests share the same refresh) and retries. If the refresh fails, the user is signed out cleanly.
- **Role-based routing:** `RequireAuth` guards each area and sends users back to the page they asked for after login.
- **URL as state:** filters, tabs and page numbers live in the URL, so refresh, back and shared links all work.
- **Live updates:** one SignalR connection per user. Handlers are chosen by role, and events only invalidate the cache; the REST API stays the source of truth.
- **Honest loading:** if any request takes more than 5 seconds (a cold start on the free tier), a "waking up the server" notice appears, and it disappears when the data arrives.

---

## 🔐 Security

- **ASP.NET Core Identity** with four roles: `Admin`, `Owner`, `Courier`, `Customer`.
- **JWT access tokens** (short-lived) + **refresh-token rotation**: each refresh issues a new refresh token and invalidates the old one.
- **Resource-based authorization:** an owner can only see and change their own restaurant; customers and couriers only see their own orders (others get `404`).
- **Login protection:** strong password rules, lockout after 5 failed attempts, and per-IP **rate limiting** on login, register and refresh (`429`).
- **CORS** allows only configured origins. **No tokens in logs** (SignalR's token in the URL is stripped from request logs).
- **No personal data in logs:** log lines use IDs, never emails, addresses, locations or free text.
- **Real client IP behind the proxy:** forwarded headers are read (one hop, from the Azure ingress), so rate limits count each visitor separately.
- **Secrets** come from environment variables or user secrets, never from committed files.

### 🎭 Public demo, privacy first

The live site is a shared demo for visitors, so it is built to collect **no personal data**:

| Risk | What the demo does |
|---|---|
| Sign-up stores emails | Sign-up is **off** (`Auth:RegistrationEnabled`, off by default). Visitors use one-click demo accounts. |
| Visitors kick each other out | Demo logins don't touch the shared user row: a 2-hour token, no stored refresh token, logout is a no-op. |
| Anyone could lock a demo account | Password login is refused for demo accounts and lockout is off for them. |
| A visitor types their home address | Demo customers pick one of **3 sample addresses**, enforced on the server. |
| The courier page sends real GPS | The demo courier shares a **fixed point** in central Berlin, within reach of all 8 restaurants. |
| Someone writes text on public pages | Names, descriptions, new dishes, reject reasons and the courier name are **locked for demo users** (`403`). Prices are limited to 1–50 €. In the UI these controls stay **visible but greyed out**, with a short note, so visitors see the full product. |
| One visitor closes a restaurant for everyone | Closing is locked, and a background job resets the demo restaurants (open, prices, sold-out dishes) every 30 minutes. |
| Privacy page | A **privacy page** is linked in the footer. No cookies, no tracking, fonts are self-hosted. |

---

## 🧪 Testing

```mermaid
pie showData
    title Automated tests by project
    "Integration tests (real containers)" : 100
    "Unit tests (domain & handlers)" : 44
    "Frontend (Vitest + Testing Library)" : 27
    "Payment worker" : 3
    "Courier worker" : 3
```

| Layer | Tools | What it proves |
|---|---|---|
| **Unit** | xUnit v3 · Moq · FluentAssertions | Domain rules (state machine, cancel/reject rules) and handler logic |
| **Integration** | WebApplicationFactory · **Testcontainers** (SQL Server, Redis, RabbitMQ) · Respawn | The real API end to end: auth, authorization, validation, outbox, concurrency |
| **Workers** | xUnit · MassTransit test harness · Moq | Payment and courier consumers react to the right events |
| **Frontend** | Vitest · React Testing Library · user-event | Login redirect, role guard, token refresh (incl. one refresh for parallel requests), cart reducer, timeline, action rules |

```bash
dotnet test OrderFlow.sln          # Docker must be running (Testcontainers)
cd frontend && npm test
```

---

## 🚀 CI/CD & deployment

Every merge to `master` goes to production with no manual step:

```mermaid
flowchart LR
    M(["Merge to master"]) --> B & FE & IAC

    subgraph CHECK["✅ Checks (every PR and push)"]
        B["Backend<br/>build + 4 test projects"]
        FE["Frontend<br/>lint · format · test · build"]
        IAC["Infrastructure<br/>Bicep lint · Terraform plan"]
    end

    subgraph DEPLOY["🚀 Deploy (master only)"]
        IMG["🐳 3 Docker images<br/>tag sha-abc1234 → GHCR"]
        ACA["☁️ Container Apps<br/>az login (OIDC) · new revision per app"]
        WAIT["⏳ Wait until every<br/>revision is ready"]
        SMOKE["🩺 Smoke test<br/>GET /health/live"]
        SWA["🌐 Static Web Apps<br/>frontend build"]
    end

    B --> IMG --> ACA --> WAIT --> SMOKE
    FE --> SWA

    style CHECK fill:#E0F7FA,stroke:#0097A7,color:#004D57
    style DEPLOY fill:#FFF3E0,stroke:#FB8C00,color:#7A3E00
```

- **No cloud passwords in GitHub:** the deploy job logs in to Azure with **OIDC** (a short-lived token GitHub gets per run), so no Azure secret is stored in the repo.
- **Deploy the exact commit:** images are tagged with the commit SHA, not only `latest`. Every deploy is a new Container Apps revision, so a rollback means switching back to the previous revision.
- **Fail loudly:** the job waits until each new revision is ready, then calls the API's health endpoint. A broken release turns the pipeline red instead of failing silently.
- **Safe pipeline:** runs on `master` are never cancelled halfway, and the whole deploy can be switched off with one repository variable (`AZURE_DEPLOY_ENABLED`).

**Branching:** `feature/*`, `fix/*`, `ci/*` … → `Develop` → `master`, always through pull requests with green checks.

**Azure (low-cost setup):**

```mermaid
flowchart TB
    U(["👤 Users"]) --> SWA["Azure Static Web Apps<br/>React SPA"]
    SWA -- "HTTPS + WebSocket" --> API
    subgraph ACA["Azure Container Apps environment"]
        API["API"]
        PAY["Payment worker"]
        COU["Courier worker"]
        MQ{{"RabbitMQ"}}
        RD[("Redis")]
    end
    API --> SQL[("Azure SQL Database<br/>free offer")]
    API <--> MQ
    PAY <--> MQ
    COU <--> MQ
    COU --> RD
    API --> RD
    GH["GHCR images"] -. "pull" .-> ACA
```

To stay at (almost) zero cost, the API scales to zero and the free Azure SQL database pauses when idle. The first request after a quiet period can take up to a minute, so the frontend shows a "waking up the server" notice instead of looking broken.

### 🧱 Infrastructure as code

Every Azure resource is described in code. Each tool owns its own resources, so they never fight:

```mermaid
flowchart TB
    subgraph BICEP["🔧 Bicep · bootstrap (runs once)"]
        ST[("Storage account<br/>Terraform state")]
        RB["Roles for the<br/>GitHub deploy login"]
    end

    subgraph TF["🏗️ Terraform · the app"]
        ENV["Container Apps environment<br/>API · 2 workers · RabbitMQ · Redis"]
        SQLDB[("Azure SQL<br/>server · database · firewall")]
        WEB["Static Web App"]
    end

    ST -- "remembers what exists" --> TF
    PR(["Pull request"]) -- "OIDC login" --> PLAN["terraform plan"]
    PLAN -- "reads" --> TF

    style BICEP fill:#E0F7FA,stroke:#0097A7,color:#004D57
    style TF fill:#FFF3E0,stroke:#FB8C00,color:#7A3E00
```

- **Why two tools:** Terraform can't create the storage it keeps its own state in. Bicep needs no state file, so it bootstraps that storage once; Terraform manages everything else.
- **Adopted, not rebuilt:** the live resources were brought in with `import` blocks until `plan` showed **0 to add, 0 to change, 0 to destroy**. Nothing was recreated.
- **Plan on every PR:** CI logs in with OIDC (pull requests from forks get no token), runs `terraform plan` and **fails the check if anything would be deleted or replaced**.
- **No secrets in code:** secret values and container images are owned outside Terraform (`ignore_changes`): secrets live in Azure, images are set by the deploy job.
- **State is locked down:** no public access, no storage keys (login only), and versioning keeps every old state.

---

## 💡 Engineering stories

Real problems from building this project, and how they were solved:

- **The flaky CI test.** Integration tests failed randomly in CI only. Two causes: the database cleanup (Respawn) deadlocked with the MassTransit outbox, and a shared connection made one failure break the next test. **Fix:** each test gets its own connection, plus a retry on SQL deadlock error `1205`.
- **Times in the wrong time zone.** `datetime2` has no time zone, so EF returned "Unspecified" dates and browsers showed local time as if it were UTC. **Fix:** one EF Core convention marks every `DateTime` as UTC when it's read.
- **Rejecting a paid order.** A restaurant that can't cook a paid order moves it to `Cancelled` and the payment to `RefundRequired` in **one domain method**, and the customer is told live.
- **A demo that looked broken.** On the free Azure tier the API sleeps, and the first request took ~47 seconds while the page showed only grey placeholders. **Fix:** a global "waking up" notice that watches every running request (TanStack Query's `useIsFetching`), tested with fake timers.
- **Images that never updated.** CI pushed new images, but Azure kept running the old ones until a new revision was created. **Fix:** a deploy job that points each container app at the commit's SHA tag, waits for the revisions to be ready and smoke tests `/health/live`.
- **Adopting live infrastructure.** The Azure setup was first built by hand. Importing it into Terraform showed that the resource group sits in a different region than its resources (code with the wrong region would have recreated everything) and that the RabbitMQ password was a plain setting. **Fix:** match the code to reality until `plan` showed zero changes, and move the password into a Container Apps secret.
- **A demo that strangers share.** One shared demo account would have signed visitors out of each other's sessions (one refresh token per user) and anyone could have locked it with five wrong passwords. **Fix:** a password-free demo login that never writes the user row, plus server-side limits so visitors can't store personal data or rewrite public pages.
- **Notifications that never break anything.** Live messages are sent only after the database commit, are typed with the enum, and never fail the HTTP request. The client treats them as "something changed, reload".

---

## 🛠️ Run it locally

**You need:** .NET 10 SDK, Docker Desktop, Node.js 22+.

```bash
# 1. Configure secrets (never committed)
cp .env.example .env               # then fill in the passwords and JWT key

# 2. Start the backend: API, workers, SQL Server, RabbitMQ, Redis, Seq
docker compose up -d --build

# 3. Start the frontend
cd frontend
npm install
npm run dev                        # http://localhost:5173
```

| Service | URL |
|---|---|
| Web app | http://localhost:5173 |
| API + Swagger | http://localhost:5000/swagger |
| Seq (logs) | http://localhost:5341 |
| RabbitMQ UI | http://localhost:15672 |

With `SeedDemoData=true`, the API creates **8 Berlin demo restaurants** with menus and three demo users. Sign in with the **"Try as …" buttons** on the home or login page (password login is turned off for demo accounts):

| Role | Email |
|---|---|
| Customer | `customer.demo@example.com` |
| Restaurant owner | `owner.demo@example.com` |
| Courier | `courier.demo@example.com` |

> 💡 **Try the full flow:** order as the customer, then use the demo bar to switch to the owner (accept, mark ready) and the courier (go online, accept, pick up, deliver). Open the order in a second browser profile to watch its timeline update by itself.

<details>
<summary><b>⚙️ Configuration reference (.env)</b></summary>

```env
PASSWORD=                        # SQL Server sa password
JwtIssuer=OrderFlow
JwtAudience=OrderFlowClients
JwtSecretKey=                    # at least 32 characters
JwtExpirationMinutes=15          # optional, default 15
JwtRefreshTokenExpirationDays=7  # optional, default 7
RabbitMQ_Username=
RabbitMQ_Password=
SeedAdminEmail=admin@orderflow.local
SeedAdminPassword=               # first admin, created at startup (empty = skip)
SeedDemoData=false               # true = demo users, restaurants and menus
SeedDemoPassword=                # password for all demo users
CorsAllowedOrigin=http://localhost:5173
Redis_ConnectionString=localhost:6379
```

The API validates the JWT settings at startup and stops with a clear message if they are invalid. Migrations, roles and seed data are applied by `DatabaseInitializer` on every start, and each step is safe to run again. Seq is optional: with no `Seq:Url`, everything logs to the console.

Frontend: `VITE_API_PROXY_TARGET` points the dev server at the API (default `http://localhost:5000`); `VITE_API_URL` is used for deployed builds. See `frontend/.env.example`.

</details>

<details>
<summary><b>📡 SignalR hub contract</b></summary>

Connect to `/hubs/orders?access_token=<JWT>`. Anonymous connections are rejected. The server picks the groups from the token's roles, so a client only receives its own events.

| Role | Group | Event | Payload |
|---|---|---|---|
| Customer | `Customer_{userId}` | `ReceiveStatusUpdate` | `{ orderId, status, message }` |
| Owner | `Restaurant_{restaurantId}` | `ReceiveNewOrder` | `{ orderId, totalAmount }` |
| Owner | `Restaurant_{restaurantId}` | `ReceiveOrderStatusUpdate` | `{ orderId, status }` |
| Courier | `Courier_{userId}` | `ReceiveAvailableOrder` | `{ orderId, restaurantName, restaurantAddress, deliveryAddress }` |

`status` is the `OrderStatus` name as text. Messages are best effort; `GET /api/v1/orders/{id}` (with its 7-step `timeline`) is the source of truth.

</details>

---

## 🗺️ Roadmap

- [x] Event-driven backend with outbox, inbox and idempotent consumers
- [x] Customer, owner and courier web apps with live updates
- [x] CI for backend and frontend, Docker images on GHCR
- [x] Azure deployment (Container Apps + Static Web Apps)
- [x] Automatic deploy on every merge to `master`, with OIDC login and a smoke test
- [x] Infrastructure as code: Bicep bootstrap + Terraform for all Azure resources, `plan` on every PR
- [ ] Refund worker for `RefundRequired` orders
- [ ] Map view of the courier's live position
- [ ] Real push notifications (Firebase) instead of the logging stub

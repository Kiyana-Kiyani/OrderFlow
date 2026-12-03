# OrderFlow: Event-Driven Order Management System

OrderFlow is a food-delivery style backend built with **.NET 10** to manage the lifecycle of orders, restaurant interactions, and courier logistics. It is a **monolithic API with two event-driven background workers** (Payment and Courier) that communicate over RabbitMQ, giving eventual consistency between order, payment, and delivery steps, and Redis-based courier location tracking.

##  Architecture & Project Structure

The solution follows **Clean Architecture** and **Domain-Driven Design (DDD)** principles, keeping business logic isolated from infrastructure dependencies.

~~~text
OrderFlow/
├── Src/
│   ├── OrderFlow.Domain/          # Aggregate roots, entities, value objects, and domain exceptions
│   ├── OrderFlow.Application/     # MediatR command/query handlers, FluentValidation behaviors, interfaces
│   ├── OrderFlow.Infrastructure/  # EF Core, ApplicationDbContext, Identity, MassTransit consumers, Redis tracking
│   ├── OrderFlow.Contracts/       # Integration events and the SignalR hub shared across projects
│   ├── OrderFlow.Api/             # REST API controllers, JWT/Refresh token endpoints, global middleware
│   ├── OrderFlow.Workers.Payment/ # Background worker that processes order payments (simulated)
│   └── OrderFlow.Worker.Courier/  # Background worker for courier matching and push notifications (stub)
└── Tests/
    ├── OrderFlow.UnitTests/       # Isolated domain and command handler tests (Moq, xUnit)
    ├── OrderFlow.IntegrationTests/# API tests with WebApplicationFactory and Testcontainers
    ├── OrderFlow.Workers.Payment.Tests/
    └── OrderFlow.Worker.Courier.Tests/
~~~

### Core Design Patterns Implemented:
* **CQRS-lite via MediatR:** Commands and queries are separate MediatR requests with their own handlers, sharing one database and EF Core model (no separate read store). Pipeline behaviors handle cross-cutting concerns like `ValidationBehavior` and `PerformanceBehavior` globally.
* **Rich Domain Models:** Aggregates encapsulate state transitions. For instance, `CustomerOrder` enforces state invariants via domain exceptions rather than allowing primitive property manipulation.
* **Transactional Outbox Pattern:** Uses the MassTransit EF Core outbox. Integration events are saved in the same database transaction as business data and dispatched to RabbitMQ afterwards, so a message is never lost or sent for a rolled-back change.

---

## Infrastructure & Tech Stack

* **Database Engine:** SQL Server managed via Entity Framework Core with explicit model configurations. Optimistic concurrency (`RowVersion`) protects critical updates.
* **Message Broker:** **MassTransit** over **RabbitMQ** coordinates async communication between the API, payment worker, and courier worker.
* **Spatial Tracking & Caching:** **Redis** stores courier locations and uses **Redis GEO search** to find nearby couriers for assignment.
* **Real-Time Streaming:** **SignalR** hubs (with an `OrderHubFilter` and a Redis backplane) broadcast order status updates to clients.
* **Push Notifications:** The Courier Worker sends notifications through an `IPushNotificationService` abstraction. The current `FirebasePushNotificationService` is a **stub that only logs**; real Firebase Cloud Messaging is not integrated yet.
* **Logging:** Serilog with Seq for structured logs.

---

##  Core Subsystems & Event Flows

### 1. Order Lifecycle & Payment
* The client triggers `PlaceOrderCommand`. An integration event `OrderPlacedIntegrationEvent` is published via the outbox.
* **`OrderFlow.Workers.Payment`** consumes the event, simulates the charge, and publishes either a `PaymentSucceededIntegrationEvent` or `PaymentFailedIntegrationEvent`.
* **`OrderFlow.Infrastructure`** consumers pick up the results to update the order state, triggering SignalR broadcasts to update the UI.

### 2. Restaurant Delivery Prep
* Restaurant owners interact with endpoints like `StartPreparingOrder` and `MarkOrderReadyForPickup`.
* Transitioning an order to a ready state publishes an `OrderReadyForPickupIntegrationEvent`.

### 3. Courier Logistics & Spatial Tracking
* **`OrderFlow.Worker.Courier`** consumes ready orders. It looks up nearby couriers using Redis GEO queries (`ICourierTrackerService`) and sends dispatch invites through the push notification abstraction (currently a logging stub).
* Couriers send their position via the `UpdateLocationCommand`, which updates their location in Redis.

### 4. Live Updates (SignalR hub contract)

Connect to **`/hubs/orders?access_token=<JWT>`**. Anonymous connections are rejected (401). The server puts the connection into groups based on the token's roles, so a client only receives its own events. An owner joins the group of **every** restaurant they own (read from the database when they connect).

| Role | Group | Event | Payload |
|---|---|---|---|
| Customer | `Customer_{userId}` | `ReceiveStatusUpdate` | `{ orderId, status, message }` |
| Owner | `Restaurant_{restaurantId}` | `ReceiveNewOrder` | `{ orderId, totalAmount }` (sent after payment succeeds) |
| Owner | `Restaurant_{restaurantId}` | `ReceiveOrderStatusUpdate` | `{ orderId, status }` (sent on `Delivered`) |
| Courier | `Courier_{userId}` | `ReceiveAvailableOrder` | `{ orderId, restaurantName, restaurantAddress, deliveryAddress }` |

`status` is the `OrderStatus` name as text: `Created`, `Preparing`, `ReadyForPickup`, `OutForDelivery`, `Delivered` or `Cancelled`.

The customer gets a `ReceiveStatusUpdate` when:

| Moment | `status` |
|---|---|
| Payment succeeded | `Created` |
| Payment declined | `Cancelled` |
| Restaurant accepts the order | `Preparing` |
| Restaurant rejects the order (a refund is required) | `Cancelled` |
| Order is ready, looking for a courier | `ReadyForPickup` |
| A courier accepted the job | `ReadyForPickup` |
| Courier picked up the order | `OutForDelivery` |
| Order delivered | `Delivered` |

Live messages are **best effort**. They are sent only after the change is saved, and a SignalR failure never fails the request. The source of truth is `GET /api/v1/orders/{id}`, which also returns a `timeline` with the time of each step. A client should reload it after reconnecting.

---

##  Identity & Security Pipeline

* **Role-Based Access Control (RBAC):** Built on ASP.NET Core Identity (`AppIdentityUser`), with four roles: `Admin`, `Owner` (restaurant owner), `Courier`, and `Customer`.
* **JWT Authentication:** Short-lived access tokens plus **refresh token rotation**: each refresh issues a new refresh token and invalidates the old one.
* **Resource-Level Authorization:** Custom authorization handlers (e.g., `RestaurantOwnerAuthorizationHandler`) ensure owners can only modify their own restaurant's data.
* **Login protection:** passwords need at least 8 characters (upper, lower, digit). After 5 wrong passwords the account is locked for 15 minutes. Login, register and refresh are rate limited per IP address (`RateLimiting:Auth`, default 10 requests per 60 seconds, then `429`).
* **CORS:** only the origins in `Cors:AllowedOrigins` may call the API from a browser (Development: `http://localhost:5173`).
* **No tokens in logs:** SignalR sends the JWT in the URL, so the logger that writes full URLs is turned down; request logging keeps only the path.

---

##  Automated Testing Strategy

* **Unit Testing:** Focuses on business rules, validation, and handler flows using xUnit v3, Moq, and FluentAssertions.
* **Integration Testing (Testcontainers):** Spins up real Docker containers for **SQL Server**, **Redis**, and **RabbitMQ**, so integration logic is verified against real infrastructure rather than in-memory substitutes.
* **CI (GitHub Actions):** `.github/workflows/github-ci-cd.yml` calls the reusable `.github/workflows/build-test.yml`, which builds the solution and runs each test project as a separate, sequential step (this avoids conflicts over Serilog's static bootstrap logger). Docker images for the API and both workers are built and pushed to GHCR only on pushes to `master`.
  ~~~bash
  # Run all tests locally (Docker Desktop must be running for Testcontainers)
  dotnet test OrderFlow.sln
  ~~~

---

##  Local Development Setup

### Prerequisites
* .NET 10 SDK
* Docker / Docker Desktop

### 1. Environment Configuration (.env)
Secrets come from environment variables, never from committed files. Copy `.env.example` to `.env` in the root directory and fill it in:

~~~env
PASSWORD=                      # SQL Server sa password
JwtIssuer=OrderFlow
JwtAudience=OrderFlowClients
JwtSecretKey=                  # at least 32 characters
JwtExpirationMinutes=15        # optional, default 15
JwtRefreshTokenExpirationDays=7  # optional, default 7
RabbitMQ_Username=
RabbitMQ_Password=
SeedAdminEmail=admin@orderflow.local
SeedAdminPassword=             # first admin, created at startup (empty = skip)
SeedDemoData=false             # true = demo users, restaurants and menus
SeedDemoPassword=              # password for all demo users
CorsAllowedOrigin=http://localhost:5173  # the frontend's URL
~~~

The API checks the JWT settings at startup and stops with a clear message if they are invalid (for example a short secret key).

### 2. Run with Docker Compose
Two modes:

~~~bash
# Development (loads docker-compose.override.yml automatically, Swagger enabled)
docker compose up -d --build

# Production-like (only the base file: Production environment, no Swagger)
docker compose -f docker-compose.yml up -d --build
~~~

The API runs on `http://localhost:5000`, Seq on `http://localhost:5341`, and the RabbitMQ UI on `http://localhost:15672`.

### 3. Database, Roles & Seed Data
On every start, the API runs the same initializer (`DatabaseInitializer`) in every environment. Each step is safe to run again:

| Step | Controlled by |
|---|---|
| Apply EF Core migrations | `Database:MigrateOnStartup` (true in Development, Testing and Docker Compose) |
| Create the roles `Admin`, `Owner`, `Courier`, `Customer` | always |
| Create the first admin | `Seed:Admin:Email` + `Seed:Admin:Password` (skipped if empty) |
| Demo data: 2 restaurants with menus, plus `owner.demo@example.com`, `courier.demo@example.com`, `customer.demo@example.com` | `Seed:DemoData:Enabled` + `Seed:DemoData:Password` |

Running the API outside Docker in Development: the admin email and demo data are already switched on in `appsettings.Development.json`, so only set the passwords as user secrets:
~~~bash
dotnet user-secrets set "Seed:Admin:Password" "<a strong password>" --project Src/OrderFlow.Api
dotnet user-secrets set "Seed:DemoData:Password" "<a strong password>" --project Src/OrderFlow.Api
~~~

To apply migrations manually:
~~~bash
dotnet ef database update --project Src/OrderFlow.Infrastructure --startup-project Src/OrderFlow.Api
~~~

### 4. Run the System
You can start individual projects manually or run the solution through your IDE (Visual Studio / Rider) using the provided `docker-compose.dcproj` configuration:
~~~bash
dotnet run --project Src/OrderFlow.Api/OrderFlow.Api.csproj
~~~

Seq is optional: if `Seq:Url` is empty, the API and the workers log to the console only.

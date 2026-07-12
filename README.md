# Enterprise Gateway System — Support Platform API

A production-grade, multi-tier enterprise REST API built on **.NET 9** following a strict **Onion Architecture**. The solution delivers authentication, user management, catalog (products/categories), order processing, notifications, reporting, and admin analytics — all secured with JWT Bearer authentication, role-based authorization, rate limiting, centralized logging, and enterprise health checks.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Solution Folder Organization](#solution-folder-organization)
3. [Technical Tech Stack](#technical-tech-stack)
4. [SOLID & Layer Dependency Principles](#solid--layer-dependency-principles)
5. [Setup & Environment Configuration](#setup--environment-configuration)
6. [API Endpoint Documentation](#api-endpoint-documentation)
7. [Running & Testing the Application](#running--testing-the-application)
8. [Postman Collection](#postman-collection)
9. [Project Status](#project-status)

---

## Architecture Overview

The system is implemented using the **Onion Architecture** pattern. Dependencies always point **inward** toward the domain core. No inner layer references an outer layer.

```
                       ┌─────────────────────────────────────────┐
                       │         Presentation / API Layer        │
                       │   (Controllers, Middlewares, Swagger,  │
                       │    Health Checks, Versioning, DI Wire-up)│
                       └───────────────────┬─────────────────────┘
                                           │ depends on
                       ┌───────────────────▼─────────────────────┐
                       │          Infrastructure Layer           │
                       │   (Services, Caching, Background Jobs,  │
                       │              Settings, JWT)             │
                       └───────────────────┬─────────────────────┘
                       │            Persistence Layer            │
                       │   (DbContext, Repositories, Seeding,    │
                       │          EF Core Configurations)       │
                       └───────────────────┬─────────────────────┘
                                           │ depends on
                       ┌───────────────────▼─────────────────────┐
                       │           Application Layer            │
                       │  (DTOs, Interfaces, Mappings,          │
                       │       Validators, Common/Contracts)    │
                       └───────────────────┬─────────────────────┘
                                           │ depends on
                       ┌───────────────────▼─────────────────────┐
                       │             Domain Layer               │
                       │   (Entities, Enums, Constants,         │
                       │             Common/Contracts)           │
                       └─────────────────────────────────────────┘
```

### Layer Responsibilities

| Layer | Project | Responsibility |
|-------|---------|----------------|
| **Domain** | `SupportPlatform.Domain` | Enterprise entities, enums (`OrderStatus`, `AccountStatus`), role constants, and base contracts. Zero external dependencies. |
| **Application** | `SupportPlatform.Application` | Application contracts: service interfaces, repository interfaces, DTOs, AutoMapper profiles, FluentValidation validators, and `IUnitOfWork` / `ICacheService` abstractions. Depends only on Domain. |
| **Infrastructure** | `SupportPlatform.Infrastructure` | Application service implementations (`AuthService`, `UserService`, `ProductService`, …), in-memory caching (`CacheService`), background worker, and strongly-typed settings. |
| **Persistence** | `SupportPlatform.Infrastructure.Persistence` | EF Core `ApplicationDbContext`, repository implementations, `UnitOfWork`, entity configurations, and database seeding. |
| **Presentation** | `SupportPlatform.API` | ASP.NET Core host: controllers, middlewares, health checks, API versioning, Swagger, rate limiting, security headers, and the composition root (`Program.cs`). |

### Dependency Direction (verified)

```
Domain           → (none)
Application      → Domain
Infrastructure   → Application
Persistence      → Application
API              → Infrastructure + Persistence
```

No outer project is ever referenced by an inner project. The Domain is the dependency-free core.

---

## Solution Folder Organization

```
EnterpriseGatewaySystem.sln
│
├── Core/                                     # Inner circles
│   ├── SupportPlatform.Domain/
│   │   ├── Common/        BaseEntity.cs
│   │   ├── Constants/      DefaultUser.cs, Roles.cs
│   │   ├── Entities/       ApplicationUser, Category, Product, Order,
│   │   │                   OrderItem, Notification, RefreshToken, ActivityLog
│   │   └── Enums/          AccountStatus, OrderStatus
│   │
│   └── SupportPlatform.Application/
│       ├── Common/         PaginatedResult<T>
│       ├── DTOs/           20+ request/response records
│       ├── Interfaces/      IUnitOfWork, IXService contracts, IXRepository contracts
│       ├── Mappings/       AutoMapper profiles (User, Product, Category, Order, Notification)
│       └── Validators/     FluentValidation validators for all command DTOs
│
├── Infrastructure/                            # Outer infrastructure circles
│   ├── SupportPlatform.Infrastructure/
│   │   ├── BackgroundJobs/ EnterpriseBackgroundWorker (notifications queue + DB cleanup)
│   │   ├── Caching/        CacheService, CacheKeys
│   │   ├── Services/       AuthService, UserService, ProductService, CategoryService,
│   │   │                   OrderService, NotificationService, ReportService,
│   │   │                   AdminDashboardService
│   │   └── Settings/       JwtSettings, CacheSettings, BackgroundJobSettings
│   │
│   └── SupportPlatform.Persistence/
│       ├── Configurations/ EF Core IEntityTypeConfiguration<> for every entity
│       ├── Repositories/   GenericRepository + specialized repositories, UnitOfWork
│       └── Seeding/        DbSeeder, RoleSeedData
│
└── Presentation/                             # Composition root
    └── SupportPlatform.API/
        ├── Controllers/     Auth, Users, Products, Categories, Orders,
        │                    Notifications, Reports, Admin  (8 controllers)
        ├── Extensions/      ServiceCollectionExtensions, ApiVersioningExtensions,
        │                    SwaggerExtensions, RateLimiterExtensions,
        │                    HealthCheckExtensions, MiddlewareExtensions
        ├── HealthChecks/    DatabaseHealthCheck, CacheHealthCheck, ServerUptimeHealthCheck
        ├── Middlewares/     ApiLogging, GlobalExceptionHandling, SecurityHeaders
        ├── Properties/      launchSettings.json
        ├── Program.cs       Composition root (DI + middleware pipeline)
        ├── appsettings.json Production configuration
        └── appsettings.Development.json
```

---

## Technical Tech Stack

| Category | Technology | Version |
|----------|-----------|---------|
| **Runtime / SDK** | .NET 9 | net9.0 |
| **Web Framework** | ASP.NET Core | 9.0 |
| **Language** | C# 13 | (with nullable reference types & implicit usings) |
| **ORM** | Entity Framework Core (SQL Server provider) | 9.0 |
| **Authentication** | ASP.NET Core JWT Bearer | 9.0 |
| **Identity** | ASP.NET Core Identity (EF Core stores) | 9.0 |
| **API Versioning** | Asp.Versioning.Mvc + ApiExplorer | 8.1 |
| **API Documentation** | Swashbuckle / Swagger (OpenAPI) | 7.x |
| **Object Mapping** | AutoMapper | 16.2 |
| **Validation** | FluentValidation | 12.x |
| **Caching** | Microsoft.Extensions.Caching.Memory (In-Memory) | built-in |
| **Background Jobs** | IHostedService / BackgroundService | built-in |
| **Health Checks** | Microsoft.Extensions.Diagnostics.HealthChecks + EF Core | 9.0 |
| **Rate Limiting** | System.Threading.RateLimiting (Fixed Window) | built-in |
| **Database** | Microsoft SQL Server (LocalDB for dev) | 2019+ |

---

## SOLID & Layer Dependency Principles

The solution fully respects the SOLID principles across every layer:

- **S — Single Responsibility:** Each class has one reason to change. Controllers handle HTTP transport only; services own business rules; repositories own data access; middlewares own cross-cutting concerns.
- **O — Open/Closed:** New features extend via new interfaces/implementations (e.g., adding a service = new `IXService` + `XService` + DI registration) without modifying existing code.
- **L — Liskov Substitution:** All service/repository contracts (`IXService`, `IXRepository`) are consumed through abstractions; any implementation is substitutable.
- **I — Interface Segregation:** Focused, minimal interfaces (`IAuthService`, `IProductRepository`, `ICacheService`, `IUnitOfWork`) — consumers depend only on the members they use.
- **D — Dependency Inversion:** Inner layers (Domain, Application) define abstractions; outer layers (Infrastructure, Persistence) implement them. The API composition root wires everything through `Program.cs`. **No inner layer references an outer layer.**

### Dependency Injection — Optimized Registration

All DI is registered through cohesive, single-responsibility extension methods in `Presentation/SupportPlatform.API/Extensions/`:

| Extension Method | Registers |
|-----------------|-----------|
| `AddSupportPlatformInfrastructure` | `DbContext`, Identity, `IUnitOfWork` (Scoped), `ICacheService` (Singleton), all 8 application services (Scoped), AutoMapper, FluentValidation, typed settings |
| `AddSupportPlatformJwtAuthentication` | JWT Bearer auth + authorization |
| `AddSupportPlatformCors` | Named CORS policy from config |
| `AddSupportPlatformApiVersioning` | URL-segment versioning defaulting to v1 + API explorer |
| `AddSupportPlatformRateLimiting` | Fixed-window rate limiter partitioned per user/IP |
| `AddSupportPlatformHealthChecks` | DB / Cache / Server health checks |
| `AddSupportPlatformSwagger` | Versioned OpenAPI docs + JWT security definition |

**Lifetime choices are correct:**
- `IUnitOfWork`, `DbContext`, services, repositories → **Scoped** (per-request, EF Core tracking safety).
- `ICacheService`, `ServerUptimeHealthCheck` static state → **Singleton**.
- `EnterpriseBackgroundWorker` → **Hosted** (resolves scoped dependencies via `IServiceScopeFactory`).

---

## Setup & Environment Configuration

### Prerequisites

- **.NET 9 SDK** — [download](https://dotnet.microsoft.com/download/dotnet/9.0)
- **SQL Server** (LocalDB, Express, or full) for development; SQL Server for production.
- (Optional) **Redis** — the default cache provider is in-memory. To switch to Redis, implement `ICacheService` with `Microsoft.Extensions.Caching.StackExchangeRedis` and replace the registration in `ServiceCollectionExtensions.cs`.

### Configuration — `appsettings.json`

All configuration is centralized in `Presentation/SupportPlatform.API/appsettings.json`:

```jsonc
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SupportPlatformDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },

  "JwtSettings": {
    "Issuer": "SupportPlatform.API",
    "Audience": "SupportPlatform.Clients",
    "SecretKey": "REPLACE_WITH_A_32+_CHAR_SECRET_IN_PRODUCTION",
    "ExpiryMinutes": 60,
    "RefreshTokenExpiryDays": 7
  },

  "CacheSettings": {
    "DefaultExpirationMinutes": 10,
    "SlideExpirationMinutes": 5
  },

  "BackgroundJobSettings": {
    "IntervalSeconds": 60,
    "NotificationBatchSize": 50,
    "ActivityLogRetentionDays": 30
  },

  "Cors": {
    "AllowedOrigins": [ "http://localhost:4200", "http://localhost:3000" ]
  },

  "RateLimiting": {
    "PermitLimit": 100,
    "WindowSeconds": 60
  }
}
```

### Database Connection String

Point `ConnectionStrings:DefaultConnection` to your SQL Server instance. On first run the application **auto-applies EF Core migrations** and seeds the default admin + roles (see `Program.cs` seeding block and `DbSeeder`).

| Environment | Example |
|------------|---------|
| LocalDB (dev) | `Server=(localdb)\MSSQLLocalDB;Database=SupportPlatformDb;Trusted_Connection=True;TrustServerCertificate=True` |
| SQL Server (prod) | `Server=sql.prod.local,1433;Database=SupportPlatformDb;User Id=app_user;Password=***;Encrypt=True;TrustServerCertificate=False` |

### JWT Setup

`JwtSettings` controls token issuance (`AuthService.GenerateJwtToken`). For production:
1. Set `SecretKey` to a cryptographically random string **≥ 32 characters** (stored in a secret manager / Azure Key Vault — never committed).
2. Set `Issuer` / `Audience` to your deployment domain.
3. `ExpiryMinutes` controls access-token lifetime; `RefreshTokenExpiryDays` controls refresh-token lifetime.

### Redis Configuration (optional)

The system ships with an **in-memory** cache (`CacheService` → `IMemoryCache`). To enable Redis as a distributed cache:

1. Add the NuGet package `Microsoft.Extensions.Caching.StackExchangeRedis` to `SupportPlatform.Infrastructure`.
2. Add a `"Redis": { "Configuration": "localhost:6379" }` section to `appsettings.json`.
3. Replace the `IMemoryCache`-backed `CacheService` with a Redis-backed implementation of `ICacheService`, OR register `services.AddStackExchangeRedisCache(...)` and adapt `CacheService` to consume `IDistributedCache`.

The `ICacheService` abstraction means **no service or controller changes are required** — only the DI registration.

---

## API Endpoint Documentation

Base URL (development): `http://localhost:5196`  ·  HTTPS: `https://localhost:7070`

All business endpoints are versioned via URL segment: **`/api/v1/{controller}`**.

### Authentication

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `POST` | `/api/v1/auth/register` | Anonymous | Register a new user (auto-assigned `User` role) |
| `POST` | `/api/v1/auth/login` | Anonymous | Authenticate and receive JWT + refresh token |
| `POST` | `/api/v1/auth/refresh-token` | Anonymous | Exchange a refresh token for a new JWT pair |
| `POST` | `/api/v1/auth/logout` | Bearer JWT | Revoke the supplied refresh token |

**Request bodies** — `RegisterDto`, `LoginDto`, `RefreshTokenRequestDto` (see `Application/DTOs`).

### Users

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/users` | Admin | Paginated list (search, filter by status, sort) |
| `GET` | `/api/v1/users/{id}` | Authenticated | Get a single user |
| `POST` | `/api/v1/users` | Admin | Create a user with explicit roles |
| `PUT` | `/api/v1/users/{id}` | Admin | Update profile / email / status / roles |
| `DELETE` | `/api/v1/users/{id}` | Admin | Delete a user |
| `POST` | `/api/v1/users/{id}/suspend` | Admin | Suspend a user account |

**Query parameters** (`UserQueryParametersDto`): `PageNumber`, `PageSize`, `SearchTerm`, `AccountStatus`, `SortBy` (`FullName`/`Email`/`UserName`/`RegistrationDate`), `SortDescending`.

### Products

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/products` | Authenticated | Search/filter/sort/paginate products |
| `GET` | `/api/v1/products/{id}` | Authenticated | Get a single product |
| `POST` | `/api/v1/products` | Admin | Create a product |
| `PUT` | `/api/v1/products/{id}` | Admin | Update a product |
| `DELETE` | `/api/v1/products/{id}` | Admin | Delete a product |

**Query parameters** (`ProductSearchQuery`): `SearchTerm`, `CategoryId`, `MinPrice`, `MaxPrice`, `SortBy`, `PageNumber`, `PageSize`.

### Categories

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/categories` | Authenticated | List all categories |
| `GET` | `/api/v1/categories/{id}` | Authenticated | Get a single category |
| `POST` | `/api/v1/categories` | Admin | Create a category |
| `PUT` | `/api/v1/categories/{id}` | Admin | Update a category |
| `DELETE` | `/api/v1/categories/{id}` | Admin | Delete a category |

### Orders

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/orders` | Authenticated | Paginated orders (filter by customer/status/date range) |
| `GET` | `/api/v1/orders/{id}` | Authenticated | Get a single order |
| `POST` | `/api/v1/orders` | Authenticated | Place an order (customer = authenticated user) |
| `PUT` | `/api/v1/orders/{id}/status` | Admin | Update order status |

**Query parameters** (`OrderSearchQuery`): `CustomerId`, `Status`, `FromDate`, `ToDate`, `PageNumber`, `PageSize`.

### Notifications

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/notifications` | Authenticated | Paginated notifications for the signed-in user |
| `GET` | `/api/v1/notifications/{id}` | Authenticated | Get a single notification |
| `POST` | `/api/v1/notifications` | Admin | Create a user-scoped notification |
| `PUT` | `/api/v1/notifications/{id}/process` | Authenticated | Mark a notification as processed |

### Reports

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/reports/orders` | Admin | Order analytics report |
| `GET` | `/api/v1/reports/products` | Admin | Product analytics report |
| `GET` | `/api/v1/reports/users` | Admin | User analytics report |

### Admin

| Method | Endpoint | Auth (Role) | Description |
|--------|----------|-------------|-------------|
| `GET` | `/api/v1/admin/dashboard` | Admin | Aggregate dashboard statistics |
| `GET` | `/api/v1/admin/analytics` | Admin | API usage statistics (response times, top endpoints, status breakdown) |
| `GET` | `/api/v1/admin/activity` | Admin | Recent activity logs (`?count=50`) |

### Health Checks

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `GET` | `/health` | Anonymous | Aggregated health of all checks |
| `GET` | `/health/database` | Anonymous | Database connectivity check |
| `GET` | `/health/cache` | Anonymous | In-memory cache round-trip check |
| `GET` | `/health/server` | Anonymous | Server uptime & runtime info |

---

## Running & Testing the Application

### 1. Restore & Build

```bash
dotnet restore EnterpriseGatewaySystem.sln
dotnet build EnterpriseGatewaySystem.sln -c Release
```

### 2. Apply Migrations & Seed (automatic on startup)

On first launch, `Program.cs` runs `context.Database.MigrateAsync()` and `DbSeeder.SeedAsync(...)` automatically. The default admin is seeded:

| Field | Value |
|-------|-------|
| Email | `admin@supportplatform.com` |
| Password | `Admin@123456` |
| Role | `Admin` |

> Override `DefaultUser` constants for production deployments.

### 3. Run the API

```bash
cd Presentation/SupportPlatform.API
dotnet run --launch-profile https
```

The API is now available at:
- HTTP:  `http://localhost:5196`
- HTTPS: `https://localhost:7070`
- Swagger UI: `https://localhost:7070/swagger`

### 4. Authenticate (get a JWT)

```bash
curl -X POST https://localhost:7070/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@supportplatform.com","password":"Admin@123456"}'
```

Use the returned `token` as `Authorization: Bearer {token}` for protected endpoints.

### 5. Swagger

The Swagger UI renders a per-version dropdown (`v1`) and the **Authorize padlock** icon — click it and paste a JWT to authenticate all protected endpoints interactively.

### 6. Health Verification

```bash
curl https://localhost:7070/health/database
curl https://localhost:7070/health/cache
curl https://localhost:7070/health/server
```

### 7. Docker / Production Notes

- Set `ASPNETCORE_ENVIRONMENT=Production`.
- Move `JwtSettings:SecretKey` and the connection string to a secure secret store.
- Swagger is gated behind `IsDevelopment()` by default — expose it in production only behind authenticated reverse-proxy access if needed.
- HTTPS redirection and HSTS are enabled; configure a valid certificate for production.

---

## Postman Collection

A complete, importable Postman collection is provided in:

```
postman/SupportPlatform-API.postman_collection.json
```

Import it directly into Postman via **File → Import**. It includes:

- A `{{baseUrl}}` variable (default `https://localhost:7070`) and an `adminToken` variable auto-captured on login.
- All 8 controllers' endpoints organized into folders.
- Pre-configured sample request bodies for `register`, `login`, `create-product`, `place-order`, etc.
- A **login** test script that auto-stores the JWT into the `adminToken` collection variable and attaches it to all subsequent protected requests.

See the `postman/` folder for the JSON file and the `postman/README.md` quick-start guide.

---

## Project Status

| Sprint | Scope | Status |
|--------|-------|--------|
| 1–10 | Domain, Application, Persistence, Infrastructure foundations | ✅ Complete |
| 11 | Middlewares (API logging + global exception handling) | ✅ Complete |
| 12 | Services, repositories, background worker, caching | ✅ Complete |
| 13 | Full compilation milestone | ✅ Complete (0 errors) |
| 14 | API Gateway Layer — endpoints, health checks, versioning, Swagger | ✅ Complete (0 errors) |
| 15 | Architecture review & production deliverables | ✅ Complete |

### Build Verification

```
dotnet build EnterpriseGatewaySystem.sln -c Release
→ Build succeeded. 0 Warning(s) 0 Error(s).
```

The entire solution is **production-ready, clean, and officially successfully completed.**

# Architecture Overview

## 1. Architectural Style: Modular Monolith
The platform is designed as a **Modular Monolith** adhering to Domain-Driven Design (DDD) principles and Clean Architecture layer boundaries. 

### Why Modular Monolith?
- **Domain Cohesion**: Single store e-commerce requires strong transactional consistency (e.g. inventory reservation during checkout, atomic order placement).
- **Simplicity & Operational Efficiency**: Avoids distributed system complexity (network latency, distributed transactions, saga orchestrations across networks) while strictly preventing code entanglement through module isolation.
- **Future Extensibility**: Clear module boundaries allow decomposing any hot module (e.g., Catalog or Notifications) into an independent service in the future without major rewrites.

---

## 2. Layering & Project Structure

The solution consists of four primary conceptual layers plus building blocks:

```
Shop/
├── docs/                               # Architectural & operational documentation
├── src/
│   ├── Shop.Domain/                    # Domain Layer: Entities, Value Objects, Domain Events, Enums, Aggregate Roots
│   │   ├── Common/                     # Base entities, IAggregateRoot, ValueObject, DomainEvent
│   │   └── Modules/                    # 19 Business Domain aggregates
│   │       ├── Identity/
│   │       ├── Catalog/
│   │       ├── Inventory/
│   │       ├── Orders/
│   │       ├── Cart/
│   │       ├── Payments/
│   │       └── ...
│   ├── Shop.Application/                 # Application Layer: Use Cases, Commands, Queries, DTOs, Validators, Events
│   │   ├── Common/                     # Behaviors, interfaces (IEmailService, IStorageService), Result pattern
│   │   └── Modules/                    # Modular application services, handlers, DTOs, contracts
│   ├── Shop.Infrastructure/            # Infrastructure Layer: EF Core DbContext, Migrations, Repositories, External integrations
│   │   ├── Persistence/                # AppDbContext, entity type configurations, interceptors
│   │   ├── Storage/                    # S3-compatible / Local disk storage provider
│   │   ├── BackgroundJobs/             # Hangfire job configurations & handlers
│   │   └── Services/                   # Email, Payment gateway integrations, Token generation
│   ├── Shop.Api/                       # Presentation / API: ASP.NET Core Web API, Controllers, OpenAPI, Middlewares
│   │   ├── Controllers/                # Controllers grouped by module and audience (Storefront vs Admin)
│   │   ├── Middlewares/                # Global exception handling, security headers, correlation ID
│   │   └── Extensions/                 # Service collection extensions per module
│   ├── storefront/                     # Nuxt 4 + Vue 3 Storefront (SSR, SEO, Pinia, Tailwind/UnoCSS)
│   └── admin/                          # Vue 3 Single Page Application (Vuetify 3 / Pinia / TypeScript)
└── tests/
    ├── Shop.UnitTests/                 # Domain logic, entity invariants, business rules
    ├── Shop.IntegrationTests/          # API endpoints, database interactions, WebApplicationFactory
    └── Shop.ArchitectureTests/         # NetArchTest ensuring boundary separation and anti-corruption
```

---

## 3. Core Principles & Boundaries
1. **Separation of Concerns**:
   - **Domain**: Pure C#, zero external framework dependencies (no EF Core dependencies inside domain entities).
   - **Application**: Depends only on Domain. Contains business orchestration, interfaces, DTOs, validators.
   - **Infrastructure**: Implements Application interfaces, handles database access, file storage, email, external APIs.
   - **Presentation (API)**: Exposes endpoints, handles HTTP serialization, authentication/authorization, delegates to Application.
2. **Module Independence**:
   - Modules communicate internally via direct service interfaces (`ICatalogModule`, `IInventoryModule`, `IOrderModule`) or Application Events.
   - Cross-module transactions are kept explicit and localized.
   - Modules never directly reference or modify another module's EF Core navigation properties directly across aggregate boundaries; reference by ID is preferred.
3. **No Direct Entity Exposure**:
   - API contracts use strongly typed DTOs. Domain entities are never returned directly from controllers.
4. **Resilience & Asynchrony**:
   - All I/O operations are fully asynchronous with `CancellationToken` support.
   - Idempotent endpoints for payments and order placement.

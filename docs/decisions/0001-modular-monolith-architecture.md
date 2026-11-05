# 1. Modular Monolith Architecture Selection

Date: 2026-11-05
Status: Accepted

## Context
The platform is a single-vendor, single-store e-commerce system that must support real commercial operations with high transactional reliability, data integrity, and low operational overhead. At the same time, clear boundaries are required between the 19 business modules to allow future extensibility and maintainability.

## Decision
We adopt a **Modular Monolith** architecture with Clean Architecture layering (Domain, Application, Infrastructure, API).

Key constraints:
1. Business logic resides purely in the backend Domain and Application layers.
2. Cross-module communication is performed via clearly typed service interfaces or domain/application events.
3. No cross-module database navigation joins that violate module ownership; foreign keys and entity IDs are used.
4. Independent presentation applications (Nuxt 4 public storefront and Vue 3 admin panel) interact with the backend exclusively via documented RESTful OpenAPI endpoints.

## Consequences
- **Pros**:
  - ACID transactions available across aggregate operations (such as inventory deduction during order creation) without two-phase commit overhead.
  - Simplified continuous integration, deployment, and monitoring.
  - Clear module boundaries prevent spaghetti dependencies.
  - Low hosting and infrastructure costs for single-store operations.
- **Cons**:
  - Requires discipline to enforce module boundaries (mitigated by architectural unit tests and code structure).

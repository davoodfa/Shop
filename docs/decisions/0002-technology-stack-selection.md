# 2. Technology Stack & Framework Selection

Date: 2026-11-05
Status: Accepted

## Context
The system requires a robust, high-performance technology stack suitable for production e-commerce operations with strong typing, SEO capabilities, and rich administrative interfaces.

## Decision
1. **Backend**:
   - .NET 10 (C# 14) for backend Web API and business logic.
   - Entity Framework Core 10 with Microsoft SQL Server for ORM and persistence.
   - Hangfire with SQL Server storage for resilient background job processing.
   - OpenAPI with Scalar / Swagger for interactive documentation.
   - Serilog for structured JSON logging.
2. **Storefront**:
   - Nuxt 4 (Vue 3, TypeScript) with SSR and Nitro engine for high SEO performance, fast first contentful paint, and rich reactive UX.
   - Pinia for state management.
   - Tailwind CSS for responsive styling.
3. **Administration Panel**:
   - Vue 3 Single Page Application (Vite + TypeScript) with Vuetify 3 / rich component suite.
   - Pinia for administrative state.

## Consequences
- Single language (TypeScript) for both frontends ensures consistent DX.
- Modern C# / .NET 10 delivers maximum execution speed, zero warning builds, minimal memory overhead, and strong compile-time type safety.
- SQL Server ensures enterprise-grade relational consistency.

# Frontend Architecture Specification

## 1. Storefront Application (Public Facing)
- **Framework**: Nuxt 4 / Vue 3 (SSR + Hybrid rendering).
- **Language**: TypeScript with strict mode.
- **State Management**: Pinia (stores for `useCartStore`, `useAuthStore`, `useCatalogStore`).
- **Styling**: Tailwind CSS / UnoCSS with responsive, mobile-first design, RTL support for Persian/Arabic if enabled.
- **SEO & Performance**:
  - Full Server-Side Rendering (SSR) for product detail pages, category listings, and CMS pages.
  - Dynamic meta tags, OpenGraph tags, canonical links, and Schema.org `Product`, `BreadcrumbList`, `Organization` JSON-LD.
  - Image optimization via `<NuxtImg>` / responsive responsive breakpoints.
  - Route prefetching and client-side page transitions.

---

## 2. Admin Panel Application (Back Office)
- **Framework**: Vue 3 SPA (Single Page Application).
- **Language**: TypeScript.
- **Component Library**: Vuetify 3 (or clean Tailwind/PrimeVue UI with rich data tables, date pickers, dialogs, charts).
- **Key Modules**:
  - Dashboard with sales metrics, charts, and low-stock alerts.
  - Catalog management: Products (with multi-tab editor for variants, images, SEO, pricing), Categories, Brands.
  - Order management: Order list, status transitions, invoice printing, shipment tracking.
  - Inventory management: Stock ledger, manual adjustments, reservation monitor.
  - Marketing & Promotions: Coupon builder, discount rules.
  - Customers & Roles management.
  - CMS & Settings.

---

## 3. API Integration & Code Sharing
- Generated API clients or strongly typed `useApi` composable wrapper based on backend OpenAPI schemas.
- Centralized error interceptor handling 401 Unauthorized (refresh token flow), 403 Forbidden, 422/400 Validation Errors, and 500 Server Errors.

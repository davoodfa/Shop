# Security Architecture & Policies

## 1. Authentication & Token Management
- **JWT (JSON Web Token)**:
  - Algorithm: HMAC-SHA256 (HS256) or RSA256 with strong secret (minimum 256-bit key).
  - Short-lived Access Tokens (15-30 minutes expiration).
  - Stored in memory or secure HTTP-only cookies.
- **Refresh Tokens**:
  - Cryptographically secure random 64-byte tokens.
  - Stored in SQL Server hashed or indexed with strict revocation timestamps.
  - Bound to user and IP / User-Agent fingerprint where feasible.
  - Rotation on every use to detect token theft.
- **Password Hashing**:
  - ASP.NET Core Identity PBKDF2 with HMAC-SHA256 / SHA512 and 100,000+ iterations or BCrypt/Argon2.

---

## 2. Authorization & Access Control
- **Role-Based Access Control (RBAC)**:
  - Standard roles: `SuperAdmin`, `StoreManager`, `CatalogManager`, `OrderManager`, `Customer`.
- **Permission-Based Policies**:
  - Granular permissions (e.g. `products:write`, `orders:cancel`, `finance:export`).
  - Enforced via ASP.NET Core authorization policies (`[Authorize(Policy = Permissions.Products.Edit)]`).

---

## 3. Threat Mitigation
- **SQL Injection**:
  - 100% parameterized queries via EF Core LINQ.
  - Raw SQL strictly audited and always parameterized (`FromSqlInterpolated`).
- **Cross-Site Scripting (XSS)**:
  - Automatic HTML encoding in Nuxt and Vue templates.
  - Sanitize rich text inputs (e.g. product descriptions and CMS pages) on backend using an HTML sanitizer (e.g. Ganss.Xss.HtmlSanitizer).
  - Content Security Policy (CSP) headers enabled.
- **Cross-Site Request Forgery (CSRF)**:
  - Stateless Bearer authentication for API.
  - SameSite cookies when cookie-based sessions are used.
- **Rate Limiting & Brute Force**:
  - ASP.NET Core RateLimiter middleware enabled on auth endpoints (`/login`, `/register`, `/forgot-password`, `/checkout`).
- **Input Validation**:
  - FluentValidation for all command and request payloads.
- **Sensitive Data & Secrets**:
  - Secrets loaded from environment variables / `appsettings.json` excluded from source control.
  - Credit card data never touches the application database (delegated to PCI-compliant gateway tokenization / iframes).

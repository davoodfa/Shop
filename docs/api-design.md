# API Design Specification

## 1. Principles & Protocols
- **Style**: RESTful JSON API.
- **Specification**: OpenAPI 3.0 / 3.1 with Scalar / Swagger UI documentation.
- **Base Paths**:
  - `/api/v1/storefront/...` - Public & authenticated customer endpoints.
  - `/api/v1/admin/...` - Protected back-office administration endpoints.
  - `/api/v1/auth/...` - Authentication & token lifecycle endpoints.

---

## 2. Standard Request & Response Structure

### Success Response Envelope
All non-paged endpoints return a consistent structured format or direct representation with standard HTTP status codes:
```json
{
  "isSuccess": true,
  "data": { ... },
  "message": null
}
```

### Paginated Response Structure
Paged queries follow standard pagination envelope:
```json
{
  "items": [ ... ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 154,
  "totalPages": 8,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

### Standard Error Response (RFC 7807 ProblemDetails compliant)
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation failures occurred.",
  "errors": {
    "Email": ["The Email field is required.", "The Email field is not a valid e-mail address."]
  },
  "traceId": "00-9f2b845f-..."
}
```

---

## 3. Core API Endpoint Groups

### Authentication & Identity (`/api/v1/auth`)
- `POST /api/v1/auth/register` - Customer registration
- `POST /api/v1/auth/login` - Authenticate with email/password; returns JWT + Refresh Token
- `POST /api/v1/auth/refresh-token` - Exchange valid refresh token for fresh JWT
- `POST /api/v1/auth/revoke-token` - Invalidate refresh token / logout
- `GET /api/v1/auth/me` - Current authenticated user details

### Storefront Catalog & Navigation (`/api/v1/storefront`)
- `GET /api/v1/storefront/categories` - Category tree
- `GET /api/v1/storefront/brands` - Active brands
- `GET /api/v1/storefront/products` - Filtered, sorted, paginated product catalog
- `GET /api/v1/storefront/products/{slug}` - Product detail with variants, images, pricing, and stock status
- `GET /api/v1/storefront/products/{id}/reviews` - Approved customer reviews

### Cart & Checkout (`/api/v1/storefront`)
- `GET /api/v1/storefront/cart` - Retrieve current cart (by auth token or `X-Guest-Cart-Id`)
- `POST /api/v1/storefront/cart/items` - Add item / variant to cart
- `PUT /api/v1/storefront/cart/items/{itemId}` - Update item quantity
- `DELETE /api/v1/storefront/cart/items/{itemId}` - Remove item
- `POST /api/v1/storefront/cart/apply-coupon` - Apply promotional code
- `POST /api/v1/storefront/checkout/initialize` - Begin checkout, create reservation
- `POST /api/v1/storefront/checkout/submit` - Place order atomically

### Customer Portal (`/api/v1/storefront/account`)
- `GET /api/v1/storefront/account/orders` - Customer's order history
- `GET /api/v1/storefront/account/orders/{id}` - Specific order details
- `GET /api/v1/storefront/account/addresses` - Saved addresses
- `POST /api/v1/storefront/account/addresses` - Add address

### Administration (`/api/v1/admin`)
- Products: `GET, POST, PUT, DELETE /api/v1/admin/products`
- Categories: `GET, POST, PUT, DELETE /api/v1/admin/categories`
- Brands: `GET, POST, PUT, DELETE /api/v1/admin/brands`
- Orders: `GET, PUT /api/v1/admin/orders` (update status, assign tracking)
- Inventory: `GET /api/v1/admin/inventory`, `POST /api/v1/admin/inventory/adjust`
- Promotions: `GET, POST, PUT, DELETE /api/v1/admin/coupons`
- Reviews: `GET /api/v1/admin/reviews/pending`, `PUT /api/v1/admin/reviews/{id}/status`
- Reports: `GET /api/v1/admin/reports/sales-summary`, `GET /api/v1/admin/reports/top-products`

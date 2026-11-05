# Deployment & DevOps Specification

## 1. Hosting Architecture
- **Backend API**: ASP.NET Core hosted via Kestrel reverse-proxied behind Nginx/Caddy or IIS, or Docker container.
- **Background Jobs**: Hangfire running in-process within ASP.NET Core Web API or separate background worker container using SQL Server storage.
- **Database**: Microsoft SQL Server (Standard / Developer / Azure SQL / Linux Container).
- **Public Storefront**: Node.js Nitro server for Nuxt SSR, or containerized Docker service.
- **Admin Panel**: Static SPA assets hosted on Nginx / CDN or served via backend reverse proxy.

---

## 2. Docker Setup
- `docker-compose.yml` defining:
  - `sqlserver`: SQL Server 2022 container with persisted volume.
  - `backend-api`: Multi-stage build .NET 9 ASP.NET Core API.
  - `storefront`: Multi-stage build Node 22 Nuxt SSR application.
  - `admin`: Static build served with lightweight Nginx.

---

## 3. Health Checks & Observability
- `/health/live`: Liveness probe indicating server process is healthy.
- `/health/ready`: Readiness probe verifying SQL Server connectivity and required dependencies.
- Structured logging via Serilog writing JSON logs to console / files.

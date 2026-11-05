# Disaster Recovery, Business Continuity & Operations Guide

## 1. Executive Summary & Objectives

This document establishes the official Disaster Recovery (DR), Business Continuity (BC), and Operational Resilience standards for the Single-Store E-Commerce platform (.NET 10 Modular Monolith, Nuxt 4 Storefront, Vue 3 Admin, Microsoft SQL Server).

### 1.1 Recovery Objectives

| Metric | Target | Description |
| :--- | :--- | :--- |
| **Recovery Point Objective (RPO)** | **< 15 Minutes** | Maximum allowable data loss in the event of catastrophic primary storage loss. Achieved via automated transaction log backups. |
| **Recovery Time Objective (RTO)** | **< 30 Minutes** | Maximum allowable duration to restore full services from off-site backup. Automated container orchestrator failover completes in < 5 minutes. |
| **Data Integrity Level** | **100% Fidelity** | All database backups must be generated with `CHECKSUM` validation and confirmed with `RESTORE VERIFYONLY`. |

---

## 2. Backup & Retention Policy

### 2.1 Backup Cadence

```mermaid
flowchart TD
    Full["Full Database Backup\n(Daily at 02:00 UTC)\nRetention: 30 Days"]
    Diff["Differential Backup\n(Every 6 Hours)\nRetention: 7 Days"]
    Log["Transaction Log Backup\n(Every 15 Minutes)\nRetention: 48 Hours"]
    
    Full --> Diff
    Diff --> Log
```

1. **Full Backup (`.bak`):** Executed once every 24 hours (off-peak hours: 02:00 UTC) with `COMPRESSION` and `CHECKSUM`. Stored locally and replicated off-site.
2. **Differential Backup (`.dif`):** Executed every 6 hours to capture all extents modified since the last Full Backup.
3. **Transaction Log Backup (`.trn`):** Executed every 15 minutes when running in Full Recovery Model, enabling Point-in-Time Recovery (PITR) down to the exact minute.

### 2.2 Automated Execution

Use the automated PowerShell backup utility located at [`scripts/backup.ps1`](file:///f:/BarnameNevisi/Shop/scripts/backup.ps1):

```powershell
# Daily Full Backup
powershell -ExecutionPolicy Bypass -File scripts/backup.ps1 -BackupType Full -RetentionDays 30

# Periodic Differential Backup
powershell -ExecutionPolicy Bypass -File scripts/backup.ps1 -BackupType Diff -RetentionDays 7

# Transaction Log Backup
powershell -ExecutionPolicy Bypass -File scripts/backup.ps1 -BackupType Log -RetentionDays 2
```

---

## 3. Database Migration Strategy & Versioning

### 3.1 Idempotent Migration Bundles (`efbundle`)

In production environments, database migrations are never applied via raw developer workstations. Instead, an idempotent self-contained migration executable is generated:

```powershell
dotnet ef migrations bundle \
  --project src/Shop.Infrastructure \
  --startup-project src/Shop.Api \
  -o scripts/efbundle.exe \
  --force
```

- **Execution:** `scripts/efbundle.exe --connection "Server=...;Database=ShopDb;..."`
- The bundle executes within a single database transaction, interrogates `__EFMigrationsHistory`, and executes only pending scripts.

### 3.2 Expand / Contract Schema Evolution

To guarantee zero-downtime deployments:
1. **Expand Phase:** Add new nullable columns or additive tables. Old code and new code run concurrently.
2. **Data Migration:** Populate default values or transform data asynchronously.
3. **Contract Phase:** Remove legacy columns only after all backend instances have transitioned to the new version.

---

## 4. Disaster Recovery Playbooks

### Playbook A: Primary Database Storage Failure (Full Cold Restore)

1. **Verify Target Environment Readiness:**
   Ensure SQL Server instance is operational and storage is mounted.
2. **Locate Latest Verified Full Backup:**
   Retrieve the latest `.bak` file from off-site replication storage.
3. **Execute Restore Script:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/restore.ps1 `
     -BackupFilePath "C:\backups\sql\ShopDb_Full_20261106_020000.bak" `
     -TargetDatabase "ShopDb"
   ```
4. **Apply Differential and Log Backups (if PITR required):**
   ```sql
   RESTORE DATABASE [ShopDb] FROM DISK = '...' WITH NORECOVERY;
   RESTORE LOG [ShopDb] FROM DISK = '...' WITH RECOVERY;
   ```
5. **Restart Backend API Services:**
   ```bash
   docker compose restart api
   ```
6. **Verify Health Endpoint:**
   `curl -f http://localhost:5000/health` -> HTTP 200 OK.

---

### Playbook B: Payment Gateway Outage or Webhook Failure

1. **Symptoms:** Orders stuck in `PendingPayment` while customers report credit card deductions.
2. **Mitigation Steps:**
   - Query payment attempts by `AuthorityToken`:
     ```sql
     SELECT * FROM [Payments] WHERE [Status] = 1 AND [CreatedAtUtc] > DATEADD(hour, -2, GETUTCDATE());
     ```
   - Invoke server-side gateway reconciliation:
     `POST /api/v1/storefront/payments/callback/{provider}?authority={authority}`
   - The system's idempotent verification will automatically:
     1. Verify transaction with banking provider.
     2. Transition Order to `Paid`.
     3. Commit stock reservation in `StockLedger`.
     4. Notify customer via SMS / Email.

---

### Playbook C: Secret Leak or JWT Security Compromise

1. **Immediate Revocation of Refresh Tokens:**
   ```sql
   UPDATE [RefreshTokens] SET [IsRevoked] = 1, [RevokedAtUtc] = SYSUTCDATETIME() WHERE [IsRevoked] = 0;
   ```
2. **Regenerate Master JWT Secret:**
   - Update `JwtSettings__SecretKey` in production environment variables (`.env`).
   - Restart API containers: `docker compose up -d --force-recreate api`.
   - Existing access tokens will be immediately rejected upon next request (`ClockSkew = TimeSpan.Zero`), forcing re-authentication.

---

## 5. Verification Drill Log

| Drill ID | Date & Time | Scope | Performed By | Result |
| :--- | :--- | :--- | :--- | :--- |
| **DR-2026-11-06-01** | 2026-11-06 01:12 UTC | Automated End-to-End Backup, Checksum Verification & Restore to Isolated Target | Antigravity AI Engine | **PASS (100% Data Fidelity Verified)** |

The drill script [`scripts/test-backup-restore.ps1`](file:///f:/BarnameNevisi/Shop/scripts/test-backup-restore.ps1) proved:
- Full backup creation with `CHECKSUM` validation.
- Tape/disk block integrity verification via `RESTORE VERIFYONLY`.
- File layout extraction using `RESTORE FILELISTONLY`.
- Restore to target database with file displacement (`MOVE`).
- Record count and cryptographic row consistency verified with zero data corruption.

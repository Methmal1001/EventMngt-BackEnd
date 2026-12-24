# EventMngt API

Backend for the VELORA event-planning and vendor-marketplace frontend: an ASP.NET Core Web API on SQL Server.

- **Stack:** .NET 9, ASP.NET Core, EF Core 9 (code-first, SQL Server), JWT auth, FluentValidation, Serilog, Swagger, xUnit.
- **Layout:** Clean Architecture.

```
src/
  EventMngt.Domain          entities, enums, business rules (no dependencies)
  EventMngt.Application     use cases (services), DTOs, validators, interfaces
  EventMngt.Infrastructure  EF Core DbContext, migrations, JWT, password hashing, seeding
  EventMngt.Api             controllers, middleware, Program.cs
tests/
  EventMngt.Tests           unit tests and integration tests (real SQL Server)
```

## Run it locally

You need the .NET 9 SDK and SQL Server. The defaults expect SQL Express at `ISDU02\SQLEXPRESS` with Windows authentication.

```bash
dotnet tool restore
dotnet run --project src/EventMngt.Api          # http://localhost:5138  → Swagger UI at /swagger
```

When it runs in Development, the API:
- applies migrations, creating **Event_DB** if it doesn't exist;
- seeds the reference data;
- creates these demo accounts:

| Role | Email | Password |
|---|---|---|
| Admin | admin@velora.lk | velora123 |
| Customer (demo) | customer@velora.lk | demo1234 |
| Vendor (demo) | vendor@velora.lk | demo1234 |

To create or update the database by hand instead:

```bash
dotnet tool run dotnet-ef database update -p src/EventMngt.Infrastructure -s src/EventMngt.Api
```

### Configuration

| Setting | Where | Notes |
|---|---|---|
| `ConnectionStrings:EventDb` | appsettings.json / `ConnectionStrings__EventDb` | Named `EventDb` on purpose, so a machine-wide `ConnectionStrings__DefaultConnection` variable can't redirect it to another database. |
| `Jwt:Key` | user-secrets or `Jwt__Key` | **Required outside Development**: 32+ random characters, never committed. In Development a temporary key is generated (tokens stop working on restart). Set a stable one with `dotnet user-secrets set "Jwt:Key" "<value>" --project src/EventMngt.Api`. |
| `Seed:*` | appsettings.Development.json | `MigrateOnStartup`, `DemoData`, `AdminPassword`, `DemoPassword`. All off or empty in production. |
| `Cors:AllowedOrigins` | appsettings.json | `http://localhost:3000` (Nuxt dev) and `http://localhost:3901`. |
| `RateLimiting:*` | appsettings.json | Per IP, per minute. Global 300; sign-in endpoints 10; contact form 5; uploads 30. |
| `Swagger:Enabled` | appsettings.json | Swagger is always on in Development; set this to `true` to show it elsewhere. |

## Conventions

### No physical deletes
- Every table has an **`IsActiveStatus`** column (bit, default 1).
- There is **no HTTP DELETE** endpoint. To delete, send **`POST /api/v1/{resource}/{id}/delete`** with an optional body `{ "reason": "..." }`.
- A delete sets `IsActiveStatus = 0` and records `DeactivatedAtUtc`, `DeactivatedBy` and `DeactivationReason`.
- Inactive rows are hidden from every query by a global filter.
- Admins can bring a row back: `POST /api/v1/{resource}/{id}/restore`, or the generic `POST /api/v1/admin/restore/{type}/{id}`.
- As a safety net, the save interceptor also turns any EF `Remove()` into a deactivation.
- Unique indexes are filtered to active rows (`[IsActiveStatus] = 1`).
- Foreign keys never cascade.

### Responses
Every response uses the same envelope:

```json
{ "success": true, "message": "optional", "data": { }, "errors": { "field": ["message"] }, "traceId": "…" }
```

| Status | Meaning |
|---|---|
| 400 | Validation failed; `errors` lists each field |
| 401 | Not signed in |
| 403 | Not allowed |
| 404 | Not found |
| 409 | Conflict or concurrent edit |
| 422 | Business rule, for example "only completed bookings can be reviewed" |
| 429 | Rate limited |
| 500 | Server error; logged with the `traceId` |

Other conventions:
- JSON is camelCase.
- Enums are snake_case strings, for example `pending_review`. Query strings accept the same spelling.
- Lists take `?page=&pageSize=&search=&sortBy=&sortDir=` and return `{ items, page, pageSize, totalCount, totalPages, hasNext, hasPrevious }`.
- The API is versioned in the URL (`/api/v1/...`).
- Every row has a `RowVersion` concurrency token.

## Security

- **Tokens:** 15-minute JWT access tokens, plus 7-day refresh tokens that rotate on every use and are stored only as SHA-256 hashes.
  - If an old refresh token is reused, the whole session is revoked.
  - Each token carries the user's security stamp. Changing or resetting a password, signing out everywhere, closing the account, or a suspension or role change by an admin all invalidate existing tokens at once.
- **Passwords:** PBKDF2 (ASP.NET Core Identity hasher). After 5 failed sign-ins the account locks for 15 minutes.
- **Enumeration protection:** forgot-password always gives the same answer. Email confirmation and password reset use single-use hashed tokens. Emails are only written to the log until an email provider is added (`IEmailSender`).
- **Roles:** `Admin`, `Customer`, `Vendor`. Every service also checks ownership.
- **Uploads:** only jpg, png, webp, gif, mp4, webm and pdf are accepted.
  - Size limits: 10 MB for images and documents, 100 MB for video.
  - The file's content must match its type, and it is saved under a random name.
  - Files are stored in `wwwroot/uploads`. Swap in blob storage for production.
- **Headers and limits:** security headers (nosniff, frame-deny, referrer and CSP), CORS allow-list, rate limiting, HSTS outside Development, and forwarded headers for reverse proxies.

## Logs and auditing

| Table | What |
|---|---|
| `AuditLogs` | Every create, update, delete and restore, with who, when, changed columns and old/new values. Password hashes, token hashes and security stamps are masked. |
| `ApiRequestLogs` | One row per API call: method, path, status, duration, user, IP and correlation ID. Bodies are not logged. |
| `ErrorLogs` | Unhandled exceptions with stack trace and correlation ID. |
| `LoginHistory` | Every sign-in attempt, successful or not, with the reason. |
| `SystemLogs` | Serilog warnings and errors. Serilog also writes to the console and `logs/eventmngt-*.log` (kept 30 days). |

- Every response carries an `X-Correlation-ID` header. Send your own and it is reused.
- Admins read the logs at `GET /api/v1/admin/logs/{audit|requests|errors|logins|system}`.
- Old rows are archived (deactivated, never removed) with `POST /api/v1/admin/logs/archive`.

## Endpoints (v1)

Full list with schemas: **/swagger**. Sample calls: [src/EventMngt.Api/EventMngt.Api.http](src/EventMngt.Api/EventMngt.Api.http).

| Area | Routes |
|---|---|
| Auth | `auth/register`, `login`, `refresh`, `logout`, `logout-all`, `change-password`, `forgot-password`, `reset-password`, `confirm-email`, `resend-confirmation`, `me` |
| My account | `me/profile` (GET/PUT), `me/preferences`, `me/close-account` |
| Catalog | `categories`, `service-types`: public reads; admin create, update, delete, restore |
| Vendors | `vendors` (search, detail, view count); `vendor/profile`, including media, FAQs, unavailable dates and verification request |
| Listings | `listings`: search, detail, mine, create, update, submit, withdraw, history; admin moderation queue and moderate; delete, restore |
| Bookings | `bookings`: request quote, mine, quote, accept, decline, start, complete, cancel, delete |
| Reviews | `reviews`: by vendor, mine, create (completed bookings only, once each), vote, report (auto-flagged at 3), vendor reply, admin moderate |
| Planning | `events`, plus tasks, guests, budget and shortlisted vendors |
| Saved | `wishlist`, `comparisons` (2–4 vendors, customers only) |
| Messaging | `conversations` and their messages, `notifications` |
| Promotions | `offers`, `ads` (always marked sponsored, kept apart from organic ranking, vendor ads need approval, impression and click counts) |
| Rewards | `rewards`: level, points history, badges, redeem; admin point rules and rewards |
| Billing | `invoices`: records only, no payment processing; mark paid, void |
| Content | `faqs`, `settings`, `enquiries` (contact form) |
| Admin | `admin/stats`, `admin/users`, `admin/vendors` (verification, featured, status), `admin/logs/*`, `admin/restore/{type}/{id}` |
| Uploads | `uploads` (multipart `file`) |
| Health | `/health` (database), `/health/live` |

### Marketplace rules
- Vendor ranking is organic: a Bayesian average of ratings plus a bonus for verified vendors. Paid ads and membership plans never change it.
- Reviews require a completed booking owned by the reviewer, so every review is verified.
- Reward points are given once per action and reference. This is enforced by a unique database index, and daily caps apply. Nothing rewards spam or fake activity.

## Tests

```bash
dotnet test
```

- **Unit tests:** booking state machine, listing moderation, soft delete, slugs.
- **Integration tests:** run the real API against a fresh **`Event_DB_Tests`** database, dropped and re-created on each run (only databases whose name ends in `_Tests` can be dropped). They cover sign-in and refresh-token reuse, account closure ending tokens, role checks, delete-by-POST hiding rows, no HTTP DELETE, and the verified-review rule.
- Set `EVENTMNGT_TEST_DB` to use another server.
- CI (GitHub Actions) runs the same tests against SQL Server in Docker and checks that the migrations match the model.

## Docker

```bash
docker build -t eventmngt-api .
docker run -p 8080:8080 -e ConnectionStrings__EventDb="Server=...;Database=Event_DB;User Id=...;Password=...;TrustServerCertificate=True" -e Jwt__Key="<32+ random chars>" eventmngt-api
```

## Upgrading to .NET 10 (LTS)

.NET 9 support ended in November 2026. To move to .NET 10 once its SDK is installed:
1. Set `<TargetFramework>net10.0</TargetFramework>` in `Directory.Build.props`.
2. Set `MicrosoftVersion` to a 10.0.x version in `Directory.Packages.props`.
3. Set the dotnet-ef version in `.config/dotnet-tools.json` to match.
4. Change the Docker images and the CI `dotnet-version` to 10.0.
5. Run `dotnet build` and `dotnet test`.

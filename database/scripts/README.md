# Database scripts

SQL for the EventMngt databases on `ISDU02\SQLEXPRESS`. Run them in SSMS (pick the database in the toolbar first) or with `sqlcmd -S "ISDU02\SQLEXPRESS" -E -C -d <database> -i <file>`.

## Which database the API uses

One switch in `src/EventMngt.Api/appsettings.json`:

```json
"Database": { "UseTestDatabase": true }
```

| Value | Connection string | Database |
|-------|-------------------|----------|
| `true` (current) | `ConnectionStrings:EventDbTest` | `Event_DB_Tests` |
| `false` | `ConnectionStrings:EventDb` | `Event_DB` (live) |

Restart the API after changing it. The first log line says which one is in use, for example `Database: EventDbTest (Event_DB_Tests)`.
The same switch can be set without editing the file: environment variable `Database__UseTestDatabase=false`.

The project uses only these two databases. The automated tests (`dotnet test`) run against `Event_DB_Tests` and never touch `Event_DB`. They don't drop or reset it: they apply pending migrations, make their own `e2e-…@example.com` accounts, and soft-delete (`IsActiveStatus = 0`) everything they created when the run ends, so the data you entered stays as it was.

## Folders

| Folder | What's in it |
|--------|--------------|
| `setup/` | `000_create_databases.sql`: creates `Event_DB` and `Event_DB_Tests` if missing. |
| `schema/` | One script per EF Core migration (`001_InitialCreate.sql`, …) and `all.sql` with all of them. Generated, idempotent (safe to run again). Use these to create or upgrade a database without running the API, for example on a server. |
| `checks/` | Read-only queries: `010_table_counts.sql` (active / deleted rows per table), `020_check_listing.sql` (everything stored for one listing; change `@Title`), `030_recent_activity.sql` (latest audit, request, sign-in and error logs), `040_deleted_rows.sql` (soft-deleted rows with who, when and why), `050_payment_proofs.sql` (proofs waiting or overdue, recent decisions, businesses waiting for payment). |
| `maintenance/` | `900_reset_test_database.sql`: drops and re-creates `Event_DB_Tests` only. Stop the API first; it re-creates the tables and demo data on its next start. |

## Keeping the scripts up to date

After every schema change:

```powershell
dotnet ef migrations add <Name> -p src/EventMngt.Infrastructure -s src/EventMngt.Api
powershell -ExecutionPolicy Bypass -File database\scripts\generate-schema-scripts.ps1
```

Commit the new migration and the regenerated `schema/` scripts together. Never edit the files in `schema/` by hand.

## Rules the scripts follow

- No `DELETE` statements on application tables: rows are deactivated (`IsActiveStatus = 0`) through the API.
- Only `maintenance/900_reset_test_database.sql` drops anything, and only `Event_DB_Tests`.

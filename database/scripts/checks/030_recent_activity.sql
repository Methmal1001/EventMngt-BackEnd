/* Latest changes, requests, sign-ins and errors. Select the database first. */
SET NOCOUNT ON;
SELECT TOP 30 CreatedAtUtc, UserEmail, Action, EntityName, EntityId, ChangedColumns FROM AuditLogs ORDER BY CreatedAtUtc DESC;
SELECT TOP 30 CreatedAtUtc, Method, Path, StatusCode, DurationMs, CorrelationId FROM ApiRequestLogs ORDER BY CreatedAtUtc DESC;
SELECT TOP 20 * FROM LoginHistory ORDER BY CreatedAtUtc DESC;
SELECT TOP 20 * FROM ErrorLogs ORDER BY CreatedAtUtc DESC;   -- should normally be empty
SELECT TOP 20 * FROM SystemLogs ORDER BY Id DESC;           -- warnings and errors from the API

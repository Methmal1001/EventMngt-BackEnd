/*
  Row counts for every table: active rows, soft-deleted rows (IsActiveStatus = 0) and total.
  Select the database first (USE Event_DB_Tests; or USE Event_DB;).
*/
SET NOCOUNT ON;
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += CASE WHEN @sql = N'' THEN N'' ELSE N' UNION ALL ' END
    + N'SELECT ' + QUOTENAME(t.name, '''') + N' AS TableName, '
    + N'ISNULL(SUM(CASE WHEN IsActiveStatus = 1 THEN 1 ELSE 0 END), 0) AS ActiveRows, '
    + N'ISNULL(SUM(CASE WHEN IsActiveStatus = 0 THEN 1 ELSE 0 END), 0) AS DeletedRows, COUNT(*) AS TotalRows FROM '
    + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
FROM sys.tables t
WHERE EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = N'IsActiveStatus');
SET @sql = N'SELECT * FROM (' + @sql + N') x ORDER BY TableName;';
EXEC sp_executesql @sql;

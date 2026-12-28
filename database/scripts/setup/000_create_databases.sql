/*
  Creates the two databases if they don't exist yet.
    Event_DB_Tests : used while "Database:UseTestDatabase" is true (appsettings.json)
    Event_DB       : the live database, used when the switch is false
  Run in SSMS against ISDU02\SQLEXPRESS, or:
    sqlcmd -S "ISDU02\SQLEXPRESS" -E -C -i database\scripts\setup\000_create_databases.sql
  Then create the tables with schema\001_InitialCreate.sql in each database
  (or just start the API in Development: it migrates and seeds the selected database).
*/
IF DB_ID(N'Event_DB_Tests') IS NULL CREATE DATABASE [Event_DB_Tests];
ALTER DATABASE [Event_DB_Tests] SET AUTO_CLOSE OFF; -- SQL Express turns this on by default; it makes the first request after idle time out
GO
IF DB_ID(N'Event_DB') IS NULL CREATE DATABASE [Event_DB];
ALTER DATABASE [Event_DB] SET AUTO_CLOSE OFF;
GO
SELECT name, create_date FROM sys.databases WHERE name IN (N'Event_DB', N'Event_DB_Tests');

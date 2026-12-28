/*
  Empties Event_DB_Tests by dropping and re-creating it. Only ever touches Event_DB_Tests.
  Afterwards start the API (Development) to create the tables and demo data again,
  or run schema\001_InitialCreate.sql in Event_DB_Tests.
  Stop the API first.
*/
USE master;
GO
IF DB_ID(N'Event_DB_Tests') IS NOT NULL
BEGIN
    ALTER DATABASE [Event_DB_Tests] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [Event_DB_Tests];
END;
GO
CREATE DATABASE [Event_DB_Tests];
GO
ALTER DATABASE [Event_DB_Tests] SET AUTO_CLOSE OFF;
GO

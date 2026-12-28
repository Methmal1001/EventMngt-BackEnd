/*
  Everything stored for one listing, table by table.
  Change @Title (or use part of it), select the database, then run (F5).
*/
SET NOCOUNT ON;
DECLARE @Title nvarchar(200) = N'TEST PHOTOS';

DECLARE @Id uniqueidentifier = (SELECT TOP 1 Id FROM Listings WHERE Title LIKE N'%' + @Title + N'%' ORDER BY CreatedAtUtc DESC);
IF @Id IS NULL BEGIN PRINT N'No listing matches "' + @Title + N'" in ' + DB_NAME() + N'.'; RETURN; END;
DECLARE @IdText nvarchar(50) = CAST(@Id AS nvarchar(50));

-- 1. Listing (IsActiveStatus 0 = deleted)
SELECT Id, Title, Slug, Status, DiscountPercent, OfferEndsAtUtc, Views, BookingCount, ImageUrl, Gallery,
       IsActiveStatus, CreatedAtUtc, CreatedBy, UpdatedAtUtc, UpdatedBy, DeactivatedAtUtc, DeactivationReason
FROM Listings WHERE Id = @Id;

-- 2. Vendor and service type
SELECT v.Name AS Vendor, v.Slug AS VendorSlug, v.Status AS VendorStatus, u.Email AS OwnerEmail, s.Name AS ServiceType
FROM Listings l
JOIN Vendors v ON v.Id = l.VendorId
JOIN Users u ON u.Id = v.OwnerUserId
JOIN ServiceTypes s ON s.Id = l.ServiceTypeId
WHERE l.Id = @Id;

-- 3. Packages
SELECT Tier, Name, Price, Description, Features, IsActiveStatus FROM ListingPackages WHERE ListingId = @Id ORDER BY Price;

-- 4. Event categories
SELECT c.Name AS Category, lc.IsActiveStatus
FROM ListingCategories lc JOIN EventCategories c ON c.Id = lc.CategoryId WHERE lc.ListingId = @Id;

-- 5. Review history (submitted / approved / ...)
SELECT Action, Note, ActorName, CreatedAtUtc FROM ListingModerationLogs WHERE ListingId = @Id ORDER BY CreatedAtUtc;

-- 6. Offers linked to the listing
SELECT Title, DiscountPercent, Code, StartsAtUtc, EndsAtUtc, IsActiveStatus FROM Offers WHERE ListingId = @Id;

-- 7. Audit trail: the listing and its child rows
SELECT Action, EntityName, UserEmail, ChangedColumns, NewValues, CreatedAtUtc
FROM AuditLogs
WHERE EntityId = @IdText OR NewValues LIKE N'%' + @IdText + N'%' OR OldValues LIKE N'%' + @IdText + N'%'
ORDER BY CreatedAtUtc;

-- 8. API requests that touched listings around that time
SELECT TOP 20 Method, Path, StatusCode, DurationMs, CorrelationId, CreatedAtUtc
FROM ApiRequestLogs WHERE Path LIKE N'%listings%' AND Method <> N'GET' ORDER BY CreatedAtUtc DESC;

/*
  Rows "deleted" through the API (POST .../delete). Nothing is removed: IsActiveStatus is set to 0.
  Shows who deleted what, when and why, for the main tables. Select the database first.
*/
SET NOCOUNT ON;
SELECT 'Listings' AS TableName, Id, Title AS Name, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM Listings WHERE IsActiveStatus = 0
UNION ALL SELECT 'Vendors', Id, Name, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM Vendors WHERE IsActiveStatus = 0
UNION ALL SELECT 'Users', Id, Email, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM Users WHERE IsActiveStatus = 0
UNION ALL SELECT 'Bookings', Id, Reference, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM Bookings WHERE IsActiveStatus = 0
UNION ALL SELECT 'Reviews', Id, Title, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM Reviews WHERE IsActiveStatus = 0
UNION ALL SELECT 'CustomerEvents', Id, Name, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM CustomerEvents WHERE IsActiveStatus = 0
UNION ALL SELECT 'ListingPackages', Id, Name, DeactivatedAtUtc, DeactivatedBy, DeactivationReason FROM ListingPackages WHERE IsActiveStatus = 0
ORDER BY DeactivatedAtUtc DESC;

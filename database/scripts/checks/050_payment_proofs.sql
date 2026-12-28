/*
  Payment proofs (bank slips) and the vendors waiting on them.
  Run against Event_DB_Tests or Event_DB. Read-only.
  Times are stored in UTC; Sri Lanka time is UTC+05:30.
*/
SET NOCOUNT ON;

-- 1. Waiting for review, nearest deadline first
SELECT p.Reference, v.Name AS Vendor, p.Purpose, p.[Plan], p.BillingCycle, p.Amount, p.Method, p.PaidOn, p.BankReference,
       p.ProofFileName, p.SubmittedAtUtc, p.ReviewDueUtc,
       CASE WHEN p.ReviewDueUtc < SYSUTCDATETIME() THEN 'OVERDUE' ELSE '' END AS Overdue
FROM PaymentSubmissions p
JOIN Vendors v ON v.Id = p.VendorId
WHERE p.IsActiveStatus = 1 AND p.Status = 'Pending'
ORDER BY p.ReviewDueUtc;

-- 2. Recent decisions
SELECT TOP 20 p.Reference, v.Name AS Vendor, p.Status, p.Amount, p.ReviewerName, p.ReviewedAtUtc, p.ReviewNote, i.Number AS Invoice, i.Status AS InvoiceStatus
FROM PaymentSubmissions p
JOIN Vendors v ON v.Id = p.VendorId
JOIN Invoices i ON i.Id = p.InvoiceId
WHERE p.IsActiveStatus = 1 AND p.Status <> 'Pending'
ORDER BY p.ReviewedAtUtc DESC;

-- 3. Business profiles hidden until their plan payment is approved
SELECT v.Name, u.Email AS Owner, v.CreatedAtUtc,
       (SELECT TOP 1 i.Number + ' · ' + i.[Plan] + ' · LKR ' + FORMAT(i.Amount, 'N0') FROM Invoices i
        WHERE i.VendorId = v.Id AND i.Status = 'Unpaid' AND i.[Plan] IS NOT NULL ORDER BY i.CreatedAtUtc DESC) AS OpenInvoice,
       (SELECT COUNT(*) FROM PaymentSubmissions p WHERE p.VendorId = v.Id AND p.Status = 'Pending') AS ProofsWaiting
FROM Vendors v
JOIN Users u ON u.Id = v.OwnerUserId
WHERE v.IsActiveStatus = 1 AND v.Status = 'PendingPayment'
ORDER BY v.CreatedAtUtc;

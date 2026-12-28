-- Sample accounts for local development and tests, the same people as in the Keycloak realm.
-- Safe to run again: it inserts only the rows that are missing.
-- No GO lines, so that the integration tests can run it as one batch.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

-- Catalog's sample data refers to the first one, who works at the Spice Garden in Pune.
INSERT INTO Accounts (Id, Email, Name, TermsVersion, TermsAcceptedAt, CreatedAt)
SELECT sample.Id, sample.Email, sample.Name, N'sample', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET()
FROM (VALUES
    ('40000000-0000-0000-0000-000000000001', N'staff@methi.local', N'Vikram Nair'),
    ('40000000-0000-0000-0000-000000000002', N'customer@methi.local', N'Asha Rao'),
    ('40000000-0000-0000-0000-000000000003', N'driver@methi.local', N'Farid Khan'),
    ('40000000-0000-0000-0000-000000000004', N'admin@methi.local', N'Meera Iyer'),
    ('40000000-0000-0000-0000-000000000005', N'multi@methi.local', N'Joseph Dsouza')
) AS sample (Id, Email, Name)
WHERE NOT EXISTS (SELECT 1 FROM Accounts AS saved WHERE saved.Email = sample.Email COLLATE Latin1_General_BIN2);

-- Only for accounts that never had a role, so that changes made by an administrator stay.
INSERT INTO AccountRoles (AccountId, Role)
SELECT account.Id, sample.Role
FROM (VALUES
    (N'staff@methi.local', N'restaurant-staff'),
    (N'customer@methi.local', N'customer'),
    (N'driver@methi.local', N'driver'),
    (N'admin@methi.local', N'admin'),
    (N'multi@methi.local', N'customer'),
    (N'multi@methi.local', N'driver')
) AS sample (Email, Role)
JOIN Accounts AS account ON account.Email = sample.Email COLLATE Latin1_General_BIN2
WHERE NOT EXISTS (SELECT 1 FROM AccountRoles AS saved WHERE saved.AccountId = account.Id)
    AND NOT EXISTS (SELECT 1 FROM RoleChanges AS change WHERE change.AccountId = account.Id);

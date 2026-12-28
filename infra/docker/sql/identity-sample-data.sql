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

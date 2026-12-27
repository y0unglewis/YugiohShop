-- REVIEW against a backup/copy of the original database before running.
-- Add snapshot columns and enlarge PasswordHash to fit PBKDF2.
-- No destructive reset, no attempt to infer historical variants.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.SalesDetails', N'U') IS NULL
    THROW 50002, 'Select the existing YugiohShop database, or use schema.sql for a new database.', 1;

IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL
    THROW 50003, 'Unexpected Users schema.', 1;

IF COL_LENGTH(N'dbo.Users', N'PasswordHash') BETWEEN 1 AND 254
    ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(255) NOT NULL;

IF COL_LENGTH(N'dbo.SalesDetails', N'VariantId') IS NULL
    ALTER TABLE dbo.SalesDetails ADD VariantId int NULL;
IF COL_LENGTH(N'dbo.SalesDetails', N'ProductName') IS NULL
    ALTER TABLE dbo.SalesDetails ADD ProductName nvarchar(200) NULL;
IF COL_LENGTH(N'dbo.SalesDetails', N'Rarity') IS NULL
    ALTER TABLE dbo.SalesDetails ADD Rarity nvarchar(60) NULL;

COMMIT;

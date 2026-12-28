-- REVIEW against a backup/copy of the original database before running.
-- Add snapshot columns and enlarge PasswordHash to fit PBKDF2.
-- No destructive reset, no attempt to infer historical variants.
SET XACT_ABORT ON;
IF DB_ID() <= 4
    THROW 50001, 'Select the existing application database, not a system database.', 1;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.SalesDetails', N'U') IS NULL
        THROW 50002, 'Select the existing YugiohShop database, or use schema.sql for a new database.', 1;

    DECLARE @type sysname, @bytes smallint, @nullable bit, @collation sysname;
    SELECT @type = TYPE_NAME(system_type_id), @bytes = max_length,
           @nullable = is_nullable, @collation = collation_name
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'PasswordHash';

    IF @type IS NULL OR @type NOT IN (N'varchar', N'nvarchar')
        THROW 50003, 'Unexpected Users.PasswordHash type; review the legacy database manually.', 1;

    -- SQL Server max_length/COL_LENGTH are measured in bytes, not characters.
    -- Do not shrink wider columns, change their nullability, or truncate existing data.
    IF @bytes <> -1 AND (CASE WHEN @type = N'nvarchar' THEN @bytes / 2 ELSE @bytes END) < 255
    BEGIN
        -- COLLATE accepts an unquoted collation name from SQL Server metadata.
        DECLARE @alter nvarchar(max) = N'ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(255) COLLATE '
            + @collation + CASE WHEN @nullable = 1 THEN N' NULL;' ELSE N' NOT NULL;' END;
        EXEC sys.sp_executesql @alter;
    END;

    IF COL_LENGTH(N'dbo.SalesDetails', N'VariantId') IS NULL
        ALTER TABLE dbo.SalesDetails ADD VariantId int NULL;
    IF COL_LENGTH(N'dbo.SalesDetails', N'ProductName') IS NULL
        ALTER TABLE dbo.SalesDetails ADD ProductName nvarchar(200) NULL;
    IF COL_LENGTH(N'dbo.SalesDetails', N'Rarity') IS NULL
        ALTER TABLE dbo.SalesDetails ADD Rarity nvarchar(60) NULL;

    COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;

-- Run in a NEW, EMPTY SQL Server database selected by the operator.
-- Never run this as a replacement for an existing store database.
SET XACT_ABORT ON;
IF DB_ID() <= 4
    THROW 50001, 'Select a new application database, not a system database.', 1;
BEGIN TRY
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50001, 'Use an empty database. Existing databases require migrate-existing.sql.', 1;

CREATE TABLE dbo.Users (
    UserId int IDENTITY PRIMARY KEY,
    Username nvarchar(100) NOT NULL UNIQUE,
    PasswordHash nvarchar(255) NOT NULL,
    Role nvarchar(30) NOT NULL CHECK (Role IN (N'admin', N'staff')),
    IsActive bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.Customers (
    CustomerId int IDENTITY PRIMARY KEY,
    Phone nvarchar(20) NOT NULL UNIQUE,
    Name nvarchar(200) NOT NULL,
    Points int NOT NULL DEFAULT 0 CHECK (Points >= 0),
    CreatedAt datetime2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE TABLE dbo.Products (
    ProductId int IDENTITY PRIMARY KEY,
    Code nvarchar(100) NOT NULL UNIQUE,
    CardCode nvarchar(100) NOT NULL DEFAULT N'',
    Name nvarchar(200) NOT NULL,
    Category nvarchar(30) NOT NULL CHECK (Category IN (N'SingleCard', N'Pack', N'FullBox')),
    Attribute nvarchar(30) NOT NULL DEFAULT N'',
    CardType nvarchar(30) NOT NULL DEFAULT N'',
    IsActive bit NOT NULL DEFAULT 1,
    CreatedAt datetime2 NOT NULL DEFAULT SYSDATETIME(),
    ImagePath nvarchar(1000) NOT NULL DEFAULT N'',
    Note nvarchar(1000) NOT NULL DEFAULT N''
);
CREATE TABLE dbo.ProductVariants (
    VariantId int IDENTITY PRIMARY KEY,
    ProductId int NOT NULL REFERENCES dbo.Products(ProductId),
    Rarity nvarchar(60) NOT NULL,
    SellPrice decimal(18,2) NOT NULL CHECK (SellPrice >= 0),
    CostPrice decimal(18,2) NOT NULL CHECK (CostPrice >= 0),
    Stock int NOT NULL DEFAULT 0 CHECK (Stock >= 0),
    UNIQUE (ProductId, Rarity)
);
CREATE TABLE dbo.SalesInvoices (
    SaleId int IDENTITY PRIMARY KEY,
    SaleDate datetime2 NOT NULL DEFAULT SYSDATETIME(),
    CustomerId int NULL REFERENCES dbo.Customers(CustomerId),
    CustomerName nvarchar(200) NULL,
    CustomerPhone nvarchar(20) NULL,
    UserId int NOT NULL REFERENCES dbo.Users(UserId),
    SubTotal decimal(18,2) NOT NULL CHECK (SubTotal >= 0),
    Discount decimal(18,2) NOT NULL CHECK (Discount >= 0),
    Total decimal(18,2) NOT NULL CHECK (Total >= 0),
    PointsEarned int NOT NULL DEFAULT 0 CHECK (PointsEarned >= 0),
    Note nvarchar(200) NULL,
    CHECK (Discount <= SubTotal AND Total = SubTotal - Discount)
);
CREATE TABLE dbo.SalesDetails (
    SaleDetailId int IDENTITY PRIMARY KEY,
    SaleId int NOT NULL REFERENCES dbo.SalesInvoices(SaleId),
    ProductId int NOT NULL REFERENCES dbo.Products(ProductId),
    -- Snapshot fields survive catalog edits; VariantId intentionally has no FK.
    VariantId int NULL,
    ProductName nvarchar(200) NULL,
    Rarity nvarchar(60) NULL,
    Qty int NOT NULL CHECK (Qty > 0),
    UnitSellPrice decimal(18,2) NOT NULL CHECK (UnitSellPrice >= 0),
    UnitCostPrice decimal(18,2) NOT NULL CHECK (UnitCostPrice >= 0),
    LineTotal decimal(18,2) NOT NULL CHECK (LineTotal >= 0),
    CHECK (LineTotal = Qty * UnitSellPrice)
);
CREATE TABLE dbo.PointTransactions (
    PointTransactionId int IDENTITY PRIMARY KEY,
    CustomerId int NOT NULL REFERENCES dbo.Customers(CustomerId),
    SaleId int NOT NULL REFERENCES dbo.SalesInvoices(SaleId),
    TxnDate datetime2 NOT NULL DEFAULT SYSDATETIME(),
    Type nvarchar(20) NOT NULL CHECK (Type IN (N'Earn', N'Redeem')),
    PointsChange int NOT NULL CHECK (PointsChange <> 0),
    BalanceAfter int NOT NULL CHECK (BalanceAfter >= 0),
    Note nvarchar(200) NULL,
    CHECK ((Type = N'Earn' AND PointsChange > 0) OR (Type = N'Redeem' AND PointsChange < 0))
);

CREATE INDEX IX_SalesInvoices_SaleDate ON dbo.SalesInvoices(SaleDate);
CREATE INDEX IX_SalesInvoices_CustomerId ON dbo.SalesInvoices(CustomerId);
CREATE INDEX IX_SalesDetails_SaleId ON dbo.SalesDetails(SaleId);
CREATE INDEX IX_Products_CardCode ON dbo.Products(CardCode);

-- Fictional demo products, no account or real customer data.
INSERT dbo.Products(Code, CardCode, Name, Category, Attribute, CardType)
VALUES (N'DEMO-001', N'DEMO-001', N'Thẻ mẫu A', N'SingleCard', N'LIGHT', N'Monster'),
       (N'DEMO-002', N'DEMO-002', N'Gói thẻ mẫu', N'Pack', N'', N'');
INSERT dbo.ProductVariants(ProductId, Rarity, SellPrice, CostPrice, Stock)
SELECT ProductId, N'Common', 25000, 12000, 10 FROM dbo.Products WHERE Code=N'DEMO-001'
UNION ALL SELECT ProductId, N'Ultra Rare', 125000, 80000, 5 FROM dbo.Products WHERE Code=N'DEMO-001'
UNION ALL SELECT ProductId, N'Default', 75000, 45000, 20 FROM dbo.Products WHERE Code=N'DEMO-002';

COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;

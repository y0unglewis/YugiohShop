using Microsoft.Data.SqlClient;
using YugiohShop;

// Intentionally fixed to LocalDB. Never use the application's normal database
// or reuse a preexisting test database; only delete names generated in this run.
const string server = @"(localdb)\MSSQLLocalDB";
string Connection(string database) => new SqlConnectionStringBuilder
{
    DataSource = server, InitialCatalog = database, IntegratedSecurity = true,
    Encrypt = SqlConnectionEncryptOption.Optional, Pooling = false, ConnectTimeout = 30
}.ConnectionString;

object? Sql(string connection, string command, params SqlParameter[] parameters)
{
    using var conn = new SqlConnection(connection);
    conn.Open();
    using var cmd = new SqlCommand(command, conn);
    cmd.Parameters.AddRange(parameters);
    cmd.CommandTimeout = 60;
    return cmd.ExecuteScalar();
}

int Number(string connection, string command) => Convert.ToInt32(Sql(connection, command));
string Script(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "database", name));
void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
void ExpectSqlError(Action action, params int[] numbers)
{
    try { action(); }
    catch (SqlException e) when (numbers.Contains(e.Number)) { return; }
    throw new InvalidOperationException("Expected SQL Server error: " + string.Join(", ", numbers));
}
void ExpectRejected(Action action, string reason)
{
    try { action(); }
    catch (InvalidOperationException e) when (e.Message.Contains(reason)) { return; }
    throw new InvalidOperationException("Expected checkout rejection: " + reason);
}

var made = new List<string>();
int passed = 0;
void Pass(string message)
{
    passed++;
    Console.WriteLine($"PASS {passed:D2}: {message}");
}
string NewDatabase()
{
    string name = "YugiohShopTest_" + Guid.NewGuid().ToString("N");
    Sql(Connection("master"), $"CREATE DATABASE [{name}];");
    made.Add(name);
    return Connection(name);
}

string? previousConnection = Environment.GetEnvironmentVariable("YUGIOHSHOP_CONNECTION_STRING");
try
{
    string db = NewDatabase();
    Sql(db, Script("schema.sql"));
    Environment.SetEnvironmentVariable("YUGIOHSHOP_CONNECTION_STRING", db);
    Assert(DbHelper.Query("SELECT * FROM dbo.Products").Rows.Count == 2, "Seed products missing.");
    Assert(Number(db, "SELECT COUNT(*) FROM dbo.ProductVariants") == 3, "Seed variants missing.");
    Assert(Number(db, "SELECT COUNT(*) FROM dbo.Users") == 0, "Schema must not create default users.");
    ExpectSqlError(() => Sql(db, Script("schema.sql")), 50001);
    Assert(Number(db, "SELECT COUNT(*) FROM dbo.Products") == 2, "Repeated initialization changed data.");
    Pass("Fresh schema, seed data, repeat-init safety, DbHelper connection");

    string digest = PasswordHasher.Hash("local-test-only-password");
    int user = Convert.ToInt32(Sql(db,
        "INSERT dbo.Users(Username,PasswordHash,Role) OUTPUT INSERTED.UserId VALUES(N'test',@hash,N'admin');",
        new SqlParameter("@hash", digest)));
    var stored = (string)DbHelper.Scalar("SELECT PasswordHash FROM dbo.Users WHERE UserId=@id",
        new SqlParameter("@id", user))!;
    Assert(stored == digest && PasswordHasher.Verify("local-test-only-password", stored), "New hash could not round-trip.");
    int customer = Number(db, "INSERT dbo.Customers(Phone,Name,Points) OUTPUT INSERTED.CustomerId VALUES(N'0000000000',N'Test Customer',500);");
    ExpectSqlError(() => Sql(db, "INSERT dbo.Customers(Phone,Name) VALUES(N'0000000000',N'Duplicate');"), 2601, 2627);
    ExpectSqlError(() => Sql(db, "UPDATE dbo.Customers SET Points=-1;"), 547);
    ExpectSqlError(() => Sql(db, "UPDATE dbo.ProductVariants SET Stock=-1;"), 547);
    ExpectSqlError(() => Sql(db, "INSERT dbo.ProductVariants(ProductId,Rarity,SellPrice,CostPrice,Stock) VALUES(-1,N'Invalid',1,1,0);"), 547);
    Pass("Password round-trip, unique phone, nonnegative balances, FK constraints");

    CartItem Variant(string rarity, int qty)
    {
        var row = DbHelper.Query(@"SELECT v.*,p.Name,p.Code,p.CardCode FROM dbo.ProductVariants v
            JOIN dbo.Products p ON p.ProductId=v.ProductId WHERE v.Rarity=@rarity",
            new SqlParameter("@rarity", rarity)).Rows[0];
        return new CartItem { ProductId=(int)row["ProductId"], VariantId=(int)row["VariantId"],
            Name=(string)row["Name"], Rarity=(string)row["Rarity"], Code=(string)row["Code"],
            CardCode=(string)row["CardCode"], SellPrice=(decimal)row["SellPrice"], CostPrice=(decimal)row["CostPrice"],
            Stock=(int)row["Stock"], Quantity=qty };
    }
    int Stock(CartItem item) => Number(db, $"SELECT Stock FROM dbo.ProductVariants WHERE VariantId={item.VariantId}");
    int SalesCount() => Number(db, "SELECT COUNT(*) FROM dbo.SalesInvoices");
    int DetailCount() => Number(db, "SELECT COUNT(*) FROM dbo.SalesDetails");
    int LedgerCount() => Number(db, "SELECT COUNT(*) FROM dbo.PointTransactions");
    int Points() => Number(db, $"SELECT Points FROM dbo.Customers WHERE CustomerId={customer}");
    int Save(CartItem[] items, int? cust = null, int points = 0, decimal discount = 0) =>
        CheckoutRepository.Save(db, user, cust, cust.HasValue ? "Test Customer" : null,
            cust.HasValue ? "0000000000" : null, items,
            CheckoutTotals.Calculate(items.Sum(i => i.LineTotal), discount, points, 500, cust.HasValue), false);

    var common = Variant("Common", 1);
    var rare = Variant("Ultra Rare", 1);
    int sale = Save(new[] { common, rare }, customer, 100, 4900);
    Assert(SalesCount() == 1 && DetailCount() == 2, "Expected one two-line invoice.");
    Assert(Stock(common) == 9 && Stock(rare) == 4, "Wrong variant decrement.");
    Assert(Number(db, $"SELECT Total FROM dbo.SalesInvoices WHERE SaleId={sale}") == 145000, "Incorrect total.");
    Assert(Points() == 545 && LedgerCount() == 2, "Wrong points or ledger.");
    Assert(Number(db, $"SELECT COUNT(*) FROM dbo.PointTransactions WHERE SaleId={sale} AND ((Type=N'Redeem' AND PointsChange=-100 AND BalanceAfter=400) OR (Type=N'Earn' AND PointsChange=145 AND BalanceAfter=545))") == 2,
        "Incorrect earn/redeem ledger history.");
    Pass("Real checkout transaction: multiple variants, discount, inventory and points");

    int invoicesBefore = SalesCount(), detailsBefore = DetailCount(), ledgerBefore = LedgerCount(), pointsBefore = Points();
    var unavailable = Variant("Ultra Rare", 99);
    ExpectRejected(() => Save(new[] { common, unavailable }, customer, 100), "không đủ tồn kho");
    Assert(SalesCount() == invoicesBefore && DetailCount() == detailsBefore && LedgerCount() == ledgerBefore &&
        Points() == pointsBefore && Stock(common) == 9 && Stock(rare) == 4, "Failed multi-line checkout leaked changes.");
    Pass("Rollback of invoice, first stock decrement and loyalty state after later line fails");

    var stale = Variant("Common", 1);
    Sql(db, $"UPDATE dbo.ProductVariants SET SellPrice=SellPrice+1000 WHERE VariantId={stale.VariantId}");
    ExpectRejected(() => Save(new[] { stale }), "không đủ tồn kho");
    Sql(db, $"UPDATE dbo.Products SET IsActive=0 WHERE ProductId={stale.ProductId}");
    var inactive = Variant("Common", 1);
    ExpectRejected(() => Save(new[] { inactive }), "không đủ tồn kho");
    Sql(db, $"UPDATE dbo.Products SET IsActive=1 WHERE ProductId={stale.ProductId}");
    Sql(db, $"UPDATE dbo.Customers SET Points=0 WHERE CustomerId={customer}");
    ExpectRejected(() => Save(new[] { inactive }, customer, 100), "Điểm khách hàng đã thay đổi");
    Assert(SalesCount() == invoicesBefore && DetailCount() == detailsBefore && Stock(common) == 9, "Rejected checkout changed sales.");
    Pass("Stale price, inactive product and stale customer points rejected");

    // Two independent connections compete for exactly one remaining unit.
    var last = Variant("Default", 1);
    Sql(db, $"UPDATE dbo.ProductVariants SET Stock=1 WHERE VariantId={last.VariantId}");
    using var gate = new Barrier(2);
    bool TryBuy()
    {
        Assert(gate.SignalAndWait(TimeSpan.FromSeconds(30)), "Concurrent test timed out waiting for second buyer.");
        try { Save(new[] { last }); return true; }
        catch (InvalidOperationException e) when (e.Message.Contains("không đủ tồn kho")) { return false; }
    }
    var first = Task.Run(TryBuy);
    var second = Task.Run(TryBuy);
    var outcomes = await Task.WhenAll(first, second);
    Assert(outcomes.Count(x => x) == 1 && Stock(last) == 0 && SalesCount() == invoicesBefore+1 && DetailCount() == detailsBefore+1,
        "Concurrent checkout did not preserve inventory/atomicity.");
    Pass("Concurrent checkout: one success for one remaining unit");

    Sql(db, $"UPDATE dbo.Products SET Name=N'Renamed' WHERE ProductId={rare.ProductId}");
    Sql(db, $"UPDATE dbo.ProductVariants SET Stock=0 WHERE VariantId={rare.VariantId}; DELETE dbo.ProductVariants WHERE VariantId={rare.VariantId};");
    Assert(Number(db, $"SELECT COUNT(*) FROM dbo.SalesDetails WHERE SaleId={sale} AND ProductName<>N'Renamed' AND VariantId={rare.VariantId} AND Rarity=N'Ultra Rare'") == 1,
        "Historical variant snapshot lost.");
    Assert(Number(db, $"SELECT Total-(SELECT SUM(Qty*UnitCostPrice) FROM dbo.SalesDetails WHERE SaleId={sale}) FROM dbo.SalesInvoices WHERE SaleId={sale}") == 53000, "Wrong net profit.");
    Pass("Historical snapshot survives catalog edits/removal; invoice net profit");

    string legacy = NewDatabase();
    Sql(legacy, Script("schema.sql"));
    // Approximate legacy schema based on the original application: no variant snapshot
    // columns and a narrower password column. This is not an original user backup.
    Sql(legacy, @"ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(128) NOT NULL;
        ALTER TABLE dbo.SalesDetails DROP COLUMN VariantId, ProductName, Rarity;
        INSERT dbo.Users(Username,PasswordHash,Role) VALUES(N'legacy',N'old-local-password',N'admin');
        INSERT dbo.SalesInvoices(UserId,SubTotal,Discount,Total) SELECT UserId,25000,0,25000 FROM dbo.Users;
        INSERT dbo.SalesDetails(SaleId,ProductId,Qty,UnitSellPrice,UnitCostPrice,LineTotal)
        SELECT s.SaleId,p.ProductId,1,25000,12000,25000 FROM dbo.SalesInvoices s CROSS JOIN dbo.Products p WHERE p.Code=N'DEMO-001';");
    Sql(legacy, Script("migrate-existing.sql"));
    Sql(legacy, Script("migrate-existing.sql"));
    Assert(Number(legacy, "SELECT COL_LENGTH(N'dbo.Users',N'PasswordHash')") == 510, "Migration did not expand nvarchar(128).");
    Assert(Number(legacy, "SELECT COUNT(*) FROM dbo.SalesDetails WHERE VariantId IS NULL AND ProductName IS NULL AND Rarity IS NULL") == 1, "Migration altered history.");
    Assert((string)Sql(legacy, "SELECT PasswordHash FROM dbo.Users")! == "old-local-password", "Migration altered legacy password.");
    Sql(legacy, "UPDATE dbo.Users SET PasswordHash=@hash WHERE Username=N'legacy'", new SqlParameter("@hash", digest));
    Assert(PasswordHasher.Verify("local-test-only-password", (string)Sql(legacy, "SELECT PasswordHash FROM dbo.Users")!), "Legacy hash upgrade failed.");
    Pass("Legacy migration: byte-length fix, safe re-run, preserved invoice and upgraded password");

    Sql(legacy, "ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(500) NOT NULL;");
    Sql(legacy, Script("migrate-existing.sql"));
    Assert(Number(legacy, "SELECT COL_LENGTH(N'dbo.Users',N'PasswordHash')") == 1000, "Migration shrank column.");
    Sql(legacy, "ALTER TABLE dbo.Users ALTER COLUMN PasswordHash varchar(128) NULL;");
    Sql(legacy, Script("migrate-existing.sql"));
    Assert(Number(legacy, "SELECT COL_LENGTH(N'dbo.Users',N'PasswordHash')") == 510 &&
           Number(legacy, "SELECT CONVERT(int,is_nullable) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'PasswordHash'") == 1,
        "Migration failed varchar conversion or changed nullability.");
    Pass("Migration preserves wider columns and existing nullability");

    string unrelated = NewDatabase();
    Sql(unrelated, "CREATE TABLE dbo.Unrelated(Id int PRIMARY KEY);");
    ExpectSqlError(() => Sql(unrelated, Script("schema.sql")), 50001);
    ExpectSqlError(() => Sql(unrelated, Script("migrate-existing.sql")), 50002);
    Assert(Number(unrelated, "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0") == 1, "Unrelated database changed.");
    Pass("Initialization/migration reject unrelated databases");

    Console.WriteLine($"Database integration: {passed}/10 scenarios passed.");
    Assert(passed == 10, "Unexpected scenario count.");
}
finally
{
    Environment.SetEnvironmentVariable("YUGIOHSHOP_CONNECTION_STRING", previousConnection);
    foreach (string name in made)
        Sql(Connection("master"), $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}];");
}

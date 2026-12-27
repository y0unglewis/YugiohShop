using YugiohShop;

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAIL: {name}");
    Console.WriteLine($"PASS: {name}");
    passed++;
}

var normal = CheckoutTotals.Calculate(200000, 20000, 5000, 10000, true);
Check(normal.Total == 175000 && normal.EarnedPoints == 175, "discount + redemption + earned points");
var guest = CheckoutTotals.Calculate(200000, 0, 5000, 10000, false);
Check(guest.Total == 200000 && guest.UsedPoints == 0 && guest.EarnedPoints == 0, "guest cannot use/earn points");
Check(CheckoutTotals.Calculate(5000, 10000, 100, 1000, true).Total == 0, "discount capped");
Check(CheckoutTotals.Calculate(5000, 0, 9000, 2000, true).UsedPoints == 2000, "balance capped");
Check(CheckoutTotals.Calculate(5000, 0, 9000, 10000, true).Total == 0, "redemption capped to amount");
Check(CheckoutTotals.Calculate(99999, -5, -10, 100, true).EarnedPoints == 0, "negative inputs and earning threshold");
Check(CheckoutTotals.Calculate(100000, 0, 0, 0, true).EarnedPoints == 100, "threshold earns 100");
string hash = PasswordHasher.Hash("test-password-123");
Check(!PasswordHasher.IsLegacy(hash) && PasswordHasher.Verify("test-password-123", hash), "password round-trip");
Check(!PasswordHasher.Verify("wrong", hash), "wrong password denied");
Check(PasswordHasher.Hash("test-password-123") != hash, "random salt");
Check(PasswordHasher.Verify("legacy-demo", "legacy-demo") && !PasswordHasher.Verify("wrong", "legacy-demo"), "legacy verification");
Check(!PasswordHasher.Verify("test-password-123", "pbkdf2-sha256$600000$???$???"), "malformed hash denied");
Console.WriteLine($"{passed} scenarios passed.");

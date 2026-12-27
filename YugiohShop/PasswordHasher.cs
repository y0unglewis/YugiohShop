using System.Security.Cryptography;
using System.Text;

namespace YugiohShop
{
    internal static class PasswordHasher
    {
        private const int Iterations = 600_000;
        private const string Prefix = "pbkdf2-sha256$";

        internal static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            return $"{Prefix}{Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        internal static bool IsLegacy(string stored) => !stored.StartsWith(Prefix, StringComparison.Ordinal);

        internal static bool Verify(string password, string stored)
        {
            // Original coursework stored plaintext in PasswordHash. Upgrade only after valid login.
            if (IsLegacy(stored))
                return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(stored));

            string[] parts = stored.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out int rounds) || rounds < 100_000 || rounds > 1_000_000)
                return false;
            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, rounds, HashAlgorithmName.SHA256, 32);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException) { return false; }
        }
    }
}

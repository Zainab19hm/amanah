using System.Security.Cryptography;

namespace Amanah
{
    // Passwords are never saved as text. We save "salt:hash" only.
    public class PasswordHelper
    {
        // Sign up: turn the password into "salt:hash"
        public static string HashPassword(string password)
        {
            // Random salt, so two users with the same password get different hashes
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            return Convert.ToBase64String(salt) + ":" +
                   Convert.ToBase64String(CreateHash(password, salt));
        }

        // Login: hash the typed password with the same salt, then compare
        public static bool VerifyPassword(string password, string storedHash)
        {
            string[] parts = storedHash.Split(':');

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] originalHash = Convert.FromBase64String(parts[1]);

            return CryptographicOperations.FixedTimeEquals(
                originalHash, CreateHash(password, salt));
        }

        private static byte[] CreateHash(string password, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                password, salt, 100000, HashAlgorithmName.SHA256, 32);
        }
    }
}

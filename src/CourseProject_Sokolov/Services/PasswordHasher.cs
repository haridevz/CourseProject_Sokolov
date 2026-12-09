using System;
using System.Security.Cryptography;
using System.Text;

namespace CourseProject_Sokolov.Services
{
    internal static class PasswordHasher
    {
        private const int SaltBytes = 16;
        private const int KeyBytes = 32;

        private const string PasswordAlphabet =
            "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@#$%&*?";

        public static string Hash(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Пароль не может быть пустым.", "password");

            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(password)))
                                   .Replace("-", string.Empty).ToLowerInvariant();
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored))
                return false;

            if (stored.Length == KeyBytes * 2)
                return FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(password)),
                                       Encoding.ASCII.GetBytes(stored.ToLowerInvariant()));

            string[] parts = stored.Split('.');
            if (parts.Length != 3)
                return false;

            int iterations;
            if (!int.TryParse(parts[0], out iterations) || iterations <= 0 || iterations > 1000000)
                return false;

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(parts[1]);
                expected = Convert.FromBase64String(parts[2]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length != SaltBytes || expected.Length != KeyBytes)
                return false;

            byte[] actual = DeriveKey(password, salt, iterations);
            return FixedTimeEquals(actual, expected);
        }

        public static string Generate(int length = 12)
        {
            if (length < 8) length = 8;
            if (length > 64) length = 64;

            var buffer = new byte[length];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buffer);
            }

            var result = new StringBuilder(length);
            for (int i = 0; i < length; i++)
                result.Append(PasswordAlphabet[buffer[i] % PasswordAlphabet.Length]);

            return result.ToString();
        }

        private static byte[] DeriveKey(string password, byte[] salt, int iterations)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(KeyBytes);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];

            return diff == 0;
        }
    }
}

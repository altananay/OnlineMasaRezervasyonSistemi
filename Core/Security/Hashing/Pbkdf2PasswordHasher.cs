using System.Security.Cryptography;

namespace Core.Security.Hashing
{
    /// <summary>
    /// PBKDF2-HMAC-SHA256 password hashing on top of the BCL — no third-party
    /// dependency. Iteration count follows OWASP's current guidance.
    /// </summary>
    public sealed class Pbkdf2PasswordHasher : IPasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 210_000;
        private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

        public PasswordHashResult Hash(string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);

            return new PasswordHashResult(hash, salt);
        }

        public bool Verify(string password, byte[] hash, byte[] salt)
        {
            if (string.IsNullOrEmpty(password) || hash.Length != HashSize || salt.Length != SaltSize)
            {
                return false;
            }

            byte[] candidate = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);

            return CryptographicOperations.FixedTimeEquals(candidate, hash);
        }
    }
}

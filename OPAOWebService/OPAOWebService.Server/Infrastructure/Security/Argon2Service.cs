using Konscious.Security.Cryptography;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace OPAOWebService.Server.Infrastructure.Security
{
    /// <summary>
    /// Argon2id password and security-key hashing service ported from rest_old and hardened for v2.0.0.
    /// </summary>
    public class Argon2Service : IArgon2Service
    {
        private const int DegreeOfParallelism = 4;
        private const int Iterations = 3;
        private const int MemorySize = 65536;

        public byte[] CreateHash(string password, byte[] salt)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be empty.", nameof(password));

            if (salt == null || salt.Length == 0)
                throw new ArgumentNullException(nameof(salt), "Salt cannot be null or empty.");

            using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = salt,
                DegreeOfParallelism = DegreeOfParallelism,
                Iterations = Iterations,
                MemorySize = MemorySize
            };

            return argon2.GetBytes(32);
        }

        public bool VerifyHash(string password, byte[] salt, byte[] storedHash)
        {
            if (storedHash == null || storedHash.Length == 0)
                throw new ArgumentNullException(nameof(storedHash), "Stored hash cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(password) || salt == null || salt.Length == 0)
                return false;

            byte[] computed = CreateHash(password, salt);
            return CryptographicOperations.FixedTimeEquals(computed, storedHash);
        }

        public byte[] GenerateSalt()
        {
            var buffer = new byte[16];
            RandomNumberGenerator.Fill(buffer);
            return buffer;
        }
    }
}

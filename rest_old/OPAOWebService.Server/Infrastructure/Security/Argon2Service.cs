using Konscious.Security.Cryptography;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text;


namespace OPAOWebService.Server.Infrastructure.Security
{
    public class Argon2Service : IArgon2Service
    {
        // Settings (Match these for both creation and validation!)
        private const int DegreeOfParallelism = 8;
        private const int Iterations = 4;
        private const int MemorySize = 65536;

        public byte[] CreateHash(string password, byte[] salt)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Password cannot be empty", nameof(password));
            }

            // Explicit protective guard clause to enforce validation rules consistently
            if (salt == null)
            {
                throw new ArgumentNullException(nameof(salt), "Salt parameter reference cannot be null.");
            }


            using (var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password)))
            {
                argon2.Salt = salt;
                argon2.DegreeOfParallelism = DegreeOfParallelism;
                argon2.Iterations = Iterations;
                argon2.MemorySize = MemorySize;
                return argon2.GetBytes(32);
            }
        }

        public bool VerifyHash(string password, byte[] salt, byte[] storedHash)
        {
            // Explicit protective guard clause to enforce validation rules consistently
            if (storedHash == null)
            {
                throw new ArgumentNullException(nameof(storedHash), "Stored hash reference cannot be null.");
            }
            byte[] newHash = CreateHash(password, salt);
            return newHash.SequenceEqual(storedHash);
        }

        public byte[] GenerateSalt()
        {
            var buffer = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) // Updated to modern non-deprecated cryptography factory
            //using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
            {
                rng.GetBytes(buffer);
            }
            return buffer;
        }
    }
}

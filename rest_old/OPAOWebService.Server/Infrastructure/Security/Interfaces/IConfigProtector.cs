namespace OPAOWebService.Server.Infrastructure.Security.Interfaces
{
    /// <summary>
    /// Provides methods for encrypting and decrypting sensitive values and configuration settings at runtime.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 27-APR-2026</para>
    /// <para><strong>Version:</strong> 1.1.0</para>
    /// <para><strong>File:</strong> IConfigProtector.cs</para>
    /// </remarks>
    public interface IConfigProtector
    {
        /// <summary>
        /// Encrypts a plain-text value using the application's secure data protection keys.
        /// </summary>
        /// <param name="plainValue">The raw text string to protect.</param>
        /// <returns>A cryptographically protected ciphertext string.</returns>
        string Encrypt(string plainValue);

        /// <summary>
        /// Decrypts a specific configuration value and validates against placeholders.
        /// </summary>
        /// <param name="encryptedValue">The protected string from config.</param>
        /// <param name="fieldName">The name of the field (for logging/errors).</param>
        /// <returns>A plain-text decrypted string.</returns>
        string Decrypt(string? encryptedValue, string fieldName);
    }
}

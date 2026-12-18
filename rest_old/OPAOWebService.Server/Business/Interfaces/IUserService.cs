using System.Threading.Tasks;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;

namespace OPAOWebService.Server.Business.Interfaces
{
    /// <summary>
    /// Defines business logic operations for user authentication and account management.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 11-JUN-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> IUserService.cs</para>
    /// </remarks>
    public interface IUserService
    {
        /// <summary>
        /// Verifies user credentials against the system data store.
        /// </summary>
        /// <param name="email">The user's registered email address.</param>
        /// <param name="password">The plain-text or hashed password to validate.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="UserDto"/> if credentials match; otherwise, null.</returns>
        Task<UserDto?> VerifyCredentialsAsync(string email, string? password);

        /// <summary>
        /// Executes a password reset operation using tokenized or secure parameters.
        /// </summary>
        /// <param name="request">The structural data containing reset token and new credentials.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains true if successful; otherwise, false.</returns>
        Task<bool> ResetPasswordAsync(ResetPasswordRequest request);
    }
}

using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Repositories;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Implements business logic operations for user authentication and account management.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 11-JUN-2026</para>
    /// <para><strong>Version:</strong> 1.1.0</para>
    /// <para><strong>File:</strong> UserService.cs</para>
    /// </remarks>
    public class UserService : IUserService
    {
        private readonly IArgon2Service _argon2Service;
        private readonly IUserRepository _userRepository;
        private readonly IConfigProtector _configProtector;

        public UserService(IArgon2Service argon2Service, IUserRepository userRepository, IConfigProtector configProtector)
        {
            _argon2Service = argon2Service;
            _userRepository = userRepository;
            _configProtector = configProtector;
        }

        public async Task<UserDto?> VerifyCredentialsAsync(string email, string password)
        {
            // 1. Call Repository layer for secure persistence lookups
            var (userId, storedHash, storedSalt) = await _userRepository.GetUserSecurityDataByEmailAsync(email);

            if (storedHash == null || storedSalt == null) return null;

            // 2. Perform the Argon2 hashing check
            if (!_argon2Service.VerifyHash(password, storedSalt, storedHash))
            {
                return null;
            }

            // 3. Build a clean user DTO map object to pass back up
            return new UserDto
            {
                Id = userId.ToString(),
                Username = email.Split('@')[0],
                Email = email
            };
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
        {
            // 1. Destructure the native C# tuple directly out of your repository layer
            var (dbKeyHash, dbKeySalt) = await _userRepository.GetSecurityKeyCredentialsByEmailAsync(request.Email);

            // Check if either item in the tuple is null (User not found or missing credentials)
            if (dbKeyHash == null || dbKeySalt == null)
            {
                return false;
            }

            // 2. Validate the incoming plain text OldSecurityKey against the database hash
            bool isOldKeyValid = _argon2Service.VerifyHash(request.OldSecurityKey, dbKeySalt, dbKeyHash);
            if (!isOldKeyValid)
            {
                return false; // Security verification failed
            }

            // 3. Generate a fresh individual cryptographic salt footprint for the new password
            byte[] newPasswordSalt = _argon2Service.GenerateSalt();
            byte[] newPasswordHash = _argon2Service.CreateHash(request.NewPassword!, newPasswordSalt);

            // 4. Generate an isolated fresh cryptographic salt footprint for the new security key
            byte[] newKeySalt = _argon2Service.GenerateSalt();
            byte[] newKeyHash = _argon2Service.CreateHash(request.NewSecurityKey!, newKeySalt);

            // 5. Commit both independent Argon2 pairs straight into your SQLCipher database
            return await _userRepository.UpdateUserCredentialsAsync(
                request.Email,
                newPasswordHash,
                newPasswordSalt,
                newKeyHash,
                newKeySalt
            );
        }

    }
}


using System.Threading.Tasks;

namespace OPAOWebService.Server.Data.Repositories.Interfaces
{
    public interface IUserRepository
    {
        // 1. Updated to return the secure Argon2 Hash and Salt tuple instead of the old DPAPI string
        Task<(byte[]? SecurityKeyHash, byte[]? SecurityKeySalt)> GetSecurityKeyCredentialsByEmailAsync(string email);

        // 2. Kept your standard password/identity extraction method
        Task<(long userId, byte[] hash, byte[] salt)> GetUserSecurityDataByEmailAsync(string email);

        // 3. Updated to pass the new security key hash and salt byte arrays instead of the encrypted string wrapper
        Task<bool> UpdateUserCredentialsAsync(
            string email,
            byte[] passwordHash,
            byte[] passwordSalt,
            byte[] securityKeyHash,
            byte[] securityKeySalt
        );
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http; // ✅ FIX: Added namespace for CookieOptions and SameSiteMode
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Implements the contract for user authentication, authorization, and credential management operations.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 28-MAY-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> AuthService.cs</para>
    /// </remarks>
    public class AuthService : IAuthService // ✅ FIX: Added interface inheritance back
    {
        private readonly ISqliteDBFactory _dbFactory;
        private readonly IArgon2Service _argon2;
        private readonly ITokenService _tokenService;
        private readonly IConfigProtector _configProtector;
        private readonly IConfiguration _configuration;
        private readonly IUserService _userService;
        private readonly IHttpContextAccessor _httpContextAccessor; 

        // Inject your dependencies along with HttpContextAccessor
        public AuthService(ITokenService tokenService, IUserService userService, IHttpContextAccessor httpContextAccessor) 
        {
            _tokenService = tokenService;
            _userService = userService;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <inheritdoc />
        public async Task<(UserDto? User, string? Token)> Login(LoginRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                return (null, null);

            // 1. Delegate credential verification to UserService
            var user = await _userService.VerifyCredentialsAsync(request.Email, request.Password);
            if (user == null) return (null, null);

            // 2. Generate security token strings
            string actualJwtToken = _tokenService.GenerateToken(user.Id.ToString(), user.Email);

            // 3. Return both items up to the controller layer
            return (user, actualJwtToken);
        }

        /// <inheritdoc />
        // 🟢 ADDED: Web Service Authentication using the exact same LoginRequest structure
        public async Task<string?> Authenticate(AuthenticateRequest request)
        {
            // 🟢 FIX 1: Return a single null string instead of a tuple (null, null)
            if (request == null || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                return null;

            // Verify credentials using the exact same database engine
            var user = await _userService.VerifyCredentialsAsync(request.Email, request.Password);

            // 🟢 FIX 2: Return null if user validation fails
            if (user == null) return null;

            // Generate the exact same high-performance JWT structure
            string actualJwtToken = _tokenService.GenerateToken(user.Id.ToString(), user.Email);

            // 🟢 FIX 3: Cleanly return the token string directly
            return actualJwtToken;
        }

        public async Task<GenericResponse> ResetPasswordAsync(ResetPasswordRequest request)
        {
            bool success = await _userService.ResetPasswordAsync(request);

            if (!success)
            {
                return new GenericResponse { Success = false, Message = "Invalid email or security key verification failed." };
            }

            return new GenericResponse { Success = true, Message = "Your password and security key have been updated successfully." };
        }
 
    }
}

